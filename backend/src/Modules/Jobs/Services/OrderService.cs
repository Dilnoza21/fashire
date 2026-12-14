using System.Text.Json;
using Fashire.Modules.AiAssistant;
using Fashire.Modules.Billing.Services;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Shared.Events;
using Fashire.Shared.Payments;
using Fashire.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Jobs.Services;

/// <param name="ImageBase64">Optional reference image (sketch or sample photo), base64 without the data: prefix. JPEG/PNG/WebP/GIF, ≤ 5 MB.</param>
public sealed record GenerateTzRequest(string Text, string? ImageBase64 = null, string? ImageContentType = null);
public sealed record CreateOrderRequest(string Title, string RawDescription, decimal BudgetAmount, int DeadlineDays,
    StructuredTz? StructuredTz, bool MakeUrgentTop, string? Provider, int? TopDurationDays = null);
public sealed record BoostOrderRequest(string? Provider, int? DurationDays = null);

public sealed record OrderDto(Guid Id, Guid ClientId, string ClientName, string Title, string RawDescription, StructuredTz? StructuredTz,
    IReadOnlyList<string> Tags, decimal BudgetAmount, int DeadlineDays, bool IsUrgentTop, DateTime? UrgentUntil, string Status,
    int ProposalsCount, bool? AlreadyApplied, DateTime CreatedAt);

public sealed record CreateOrderResult(OrderDto Order, PaymentResultDto? Payment);

public sealed class OrderService(DbContext db, IAiAssistant ai, BillingService billing)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const int MaxReferenceImageBytes = 5 * 1024 * 1024;

    public async Task<Result<StructuredTz>> GenerateTzAsync(GenerateTzRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Text) || req.Text.Trim().Length < 10)
            return Error.Validation("text_too_short", "Vazifani kamida 10 ta belgida yozing");
        if (req.Text.Length > 5000) return Error.Validation("text_too_long", "Matn 5000 belgidan oshmasin");

        byte[]? image = null;
        if (!string.IsNullOrWhiteSpace(req.ImageBase64))
        {
            var b64 = req.ImageBase64.Contains(',') && req.ImageBase64.StartsWith("data:") ? req.ImageBase64[(req.ImageBase64.IndexOf(',') + 1)..] : req.ImageBase64;
            try { image = Convert.FromBase64String(b64); }
            catch (FormatException) { return Error.Validation("invalid_image", "Rasm base64 formatida emas"); }
            if (image.Length > MaxReferenceImageBytes) return Error.Validation("image_too_large", "Referens rasm 5 MB dan oshmasin");
            if (req.ImageContentType?.ToLowerInvariant() is not ("image/jpeg" or "image/jpg" or "image/png" or "image/webp" or "image/gif"))
                return Error.Validation("invalid_image_type", "Referens rasm JPG, PNG, WebP yoki GIF bo'lsin");
        }
        return await ai.GenerateTzAsync(req.Text, image, req.ImageContentType?.ToLowerInvariant(), ct);
    }

    public async Task<Result<CreateOrderResult>> CreateAsync(Guid clientId, CreateOrderRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Title)) return Error.Validation("title_required", "Sarlavha kiriting");
        if (string.IsNullOrWhiteSpace(req.RawDescription)) return Error.Validation("description_required", "Tavsif kiriting");
        if (req.BudgetAmount < 10_000) return Error.Validation("invalid_budget", "Byudjet kamida 10 000 so'm");
        if (req.DeadlineDays is < 1 or > 365) return Error.Validation("invalid_deadline", "Muddat 1-365 kun");
        var topDays = req.TopDurationDays ?? Prices.BoostDurationDays;
        if (req.MakeUrgentTop && Prices.TopOrder(topDays) is null) return Error.Validation("invalid_duration", "Top muddati: 7 yoki 14 kun");

        var order = new Order
        {
            ClientId = clientId,
            Title = req.Title.Trim(),
            RawDescription = req.RawDescription.Trim(),
            StructuredTzJson = req.StructuredTz is null ? null : JsonSerializer.Serialize(req.StructuredTz, Json),
            Tags = req.StructuredTz?.Tags.ToList() ?? [],
            BudgetAmount = req.BudgetAmount,
            DeadlineDays = req.DeadlineDays,
        };
        db.Add(order);

        PaymentResultDto? payment = null;
        if (req.MakeUrgentTop)
        {
            var pay = await billing.StartPaymentAsync(clientId, PaymentPurpose.TopOrderBoost, Prices.TopOrder(topDays)!.Value, req.Provider,
                order.Id, null, ct, save: false, durationDays: topDays);
            if (pay.IsFailure) return pay.Error!;
            payment = pay.Value;
        }
        await db.SaveChangesAsync(ct);
        return new CreateOrderResult((await GetAsync(order.Id, null, ct)).Value!, payment);
    }

    public async Task<Result<PaymentResultDto>> BoostTopAsync(Guid clientId, Guid orderId, string? provider, int? durationDays, CancellationToken ct)
    {
        var order = await db.Set<Order>().FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return Error.NotFound("Buyurtma");
        if (order.ClientId != clientId) return Error.Forbidden();
        if (order.Status != OrderStatus.Open) return Error.Conflict("order_not_open", "Faqat ochiq buyurtmani Topga chiqarish mumkin");
        var days = durationDays ?? Prices.BoostDurationDays;
        if (Prices.TopOrder(days) is not { } price) return Error.Validation("invalid_duration", "Top muddati: 7 yoki 14 kun");
        return await billing.StartPaymentAsync(clientId, PaymentPurpose.TopOrderBoost, price, provider, order.Id, null, ct, durationDays: days);
    }

    /// <summary>Order feed for designers: active "SHOSHILINCH/Top" orders first, then newest.</summary>
    public async Task<List<OrderDto>> GetFeedAsync(Guid? designerId, string? search, string? tag, int page, int pageSize, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var q = Query().Where(o => o.Status == OrderStatus.Open);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = $"%{search.Trim()}%";
            q = q.Where(o => EF.Functions.ILike(o.Title, s) || EF.Functions.ILike(o.RawDescription, s));
        }
        var list = await q
            .OrderByDescending(o => o.IsUrgentTop && (o.UrgentUntil == null || o.UrgentUntil > now))
            .ThenByDescending(o => o.CreatedAt)
            .ToListAsync(ct);
        if (!string.IsNullOrWhiteSpace(tag))
        {
            var t = tag.StartsWith('#') ? tag : "#" + tag;
            list = list.Where(o => o.Tags.Contains(t, StringComparer.OrdinalIgnoreCase)).ToList();
        }
        list = list.Skip(Math.Max(0, page - 1) * pageSize).Take(pageSize).ToList();
        return await MapAsync(list, designerId, ct);
    }

    public async Task<List<OrderDto>> GetClientOrdersAsync(Guid clientId, CancellationToken ct)
    {
        var list = await Query().Where(o => o.ClientId == clientId).OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        return await MapAsync(list, null, ct);
    }

    public async Task<Result<OrderDto>> GetAsync(Guid id, Guid? viewerDesignerId, CancellationToken ct)
    {
        var o = await Query().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (o is null) return Error.NotFound("Buyurtma");
        return (await MapAsync([o], viewerDesignerId, ct))[0];
    }

    public async Task<Result> CancelAsync(Guid clientId, Guid orderId, CancellationToken ct)
    {
        var order = await db.Set<Order>().Include(o => o.Proposals).FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return Error.NotFound("Buyurtma");
        if (order.ClientId != clientId) return Error.Forbidden();
        if (order.Status != OrderStatus.Open) return Error.Conflict("order_not_open", "Faqat ochiq buyurtmani bekor qilish mumkin");
        order.Status = OrderStatus.Cancelled;
        foreach (var p in order.Proposals.Where(p => p.Status == ProposalStatus.Pending)) p.Status = ProposalStatus.Rejected;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private IQueryable<Order> Query() => db.Set<Order>().AsNoTracking();

    private async Task<List<OrderDto>> MapAsync(List<Order> orders, Guid? designerId, CancellationToken ct)
    {
        var ids = orders.Select(o => o.Id).ToList();
        var clientIds = orders.Select(o => o.ClientId).Distinct().ToList();
        var counts = await db.Set<Proposal>().Where(p => ids.Contains(p.OrderId)).GroupBy(p => p.OrderId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var names = await db.Set<User>().Where(u => clientIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        HashSet<Guid> applied = designerId is null ? [] :
            (await db.Set<Proposal>().Where(p => p.DesignerId == designerId && ids.Contains(p.OrderId)).Select(p => p.OrderId).ToListAsync(ct)).ToHashSet();

        var now = DateTime.UtcNow;
        return orders.Select(o => new OrderDto(o.Id, o.ClientId, names.GetValueOrDefault(o.ClientId, ""), o.Title, o.RawDescription,
            o.StructuredTzJson is null ? null : JsonSerializer.Deserialize<StructuredTz>(o.StructuredTzJson, Json),
            o.Tags, o.BudgetAmount, o.DeadlineDays, o.IsUrgentActive(now), o.UrgentUntil, o.Status.ToString(),
            counts.GetValueOrDefault(o.Id), designerId is null ? null : applied.Contains(o.Id), o.CreatedAt)).ToList();
    }
}
