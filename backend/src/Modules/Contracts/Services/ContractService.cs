using Fashire.Modules.Billing.Commission;
using Fashire.Modules.Billing.Services;
using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Shared.Events;
using Fashire.Shared.Results;
using Fashire.Shared.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fashire.Modules.Contracts.Services;

public sealed record FundContractRequest(string? Provider);
public sealed record OpenDisputeRequest(string Reason);
public sealed record ResolveDisputeRequest(string Decision, string? AdminNote);
public sealed record DeliverableFile(Stream Content, string FileName, string ContentType, long Length);

public sealed record DisputeDto(Guid Id, Guid ContractId, Guid OpenedByUserId, string OpenedByName, string Reason, string Status,
    string? AdminNote, DateTime CreatedAt, DateTime? ResolvedAt);

public sealed record ContractDto(Guid Id, Guid OrderId, string OrderTitle, Guid ProposalId, Guid ClientId, string ClientName,
    Guid DesignerId, string DesignerName, decimal TotalAmount, decimal CommissionPercent, decimal CommissionAmount,
    decimal DesignerNetAmount, string Status, string? WatermarkedPreviewUrl, bool HasDeliverable, string? DeliverableFileName,
    DateTime? FundedAt, DateTime? SubmittedAt, DateTime? AutoReleaseAt, DateTime? ApprovedAt, DateTime CreatedAt, DisputeDto? Dispute);

public sealed record DeliverableLinkDto(string Url, string FileName, DateTime ExpiresAt);

public sealed class ContractService(DbContext db, BillingService billing, CommissionCalculator commission, IFileStorage storage,
    WatermarkService watermark, IPublisher publisher, ILogger<ContractService> logger)
{
    public const long MaxDeliverableBytes = 50 * 1024 * 1024;
    private static readonly TimeSpan DownloadLinkTtl = TimeSpan.FromMinutes(15);

    // ---------- 1. Proposal accepted → contract (AwaitingFunding) ----------
    public async Task<Result<ContractDto>> AcceptProposalAsync(Guid clientId, Guid proposalId, CancellationToken ct)
    {
        var proposal = await db.Set<Proposal>().Include(p => p.Order).ThenInclude(o => o.Proposals)
            .FirstOrDefaultAsync(p => p.Id == proposalId, ct);
        if (proposal is null) return Error.NotFound("Ariza");
        var order = proposal.Order;
        if (order.ClientId != clientId) return Error.Forbidden();
        if (order.Status != OrderStatus.Open || proposal.Status != ProposalStatus.Pending)
            return Error.Conflict("not_acceptable", "Bu arizani qabul qilib bo'lmaydi");

        var designer = await db.Set<DesignerProfile>().FirstAsync(d => d.UserId == proposal.DesignerId, ct);
        var estimate = commission.Calculate(proposal.ProposedPrice, designer, DateTime.UtcNow);

        var contract = new Contract
        {
            OrderId = order.Id, ProposalId = proposal.Id, ClientId = order.ClientId, DesignerId = proposal.DesignerId,
            TotalAmount = proposal.ProposedPrice,
            // Estimate shown to both parties; recalculated at release time with the designer's PRO status then.
            CommissionPercent = estimate.Percent, CommissionAmount = estimate.Commission, DesignerNetAmount = estimate.DesignerNet,
        };
        proposal.Status = ProposalStatus.Accepted;
        foreach (var other in order.Proposals.Where(p => p.Id != proposal.Id && p.Status == ProposalStatus.Pending))
            other.Status = ProposalStatus.Rejected;
        order.Status = OrderStatus.InProgress;

        db.Add(contract);
        await db.SaveChangesAsync(ct);
        return (await GetAsync(contract.Id, clientId, false, ct));
    }

    // ---------- 2. Client funds escrow (Payme/Click) ----------
    public async Task<Result<PaymentResultDto>> FundAsync(Guid clientId, Guid contractId, string? provider, CancellationToken ct)
    {
        var c = await db.Set<Contract>().FirstOrDefaultAsync(x => x.Id == contractId, ct);
        if (c is null) return Error.NotFound("Bitim");
        if (c.ClientId != clientId) return Error.Forbidden();
        if (c.Status != ContractStatus.AwaitingFunding) return Error.Conflict("already_funded", "Bitim allaqachon to'langan");
        return await billing.StartPaymentAsync(clientId, PaymentPurpose.EscrowDeposit, c.TotalAmount, provider, c.Id, c.Id, ct);
    }

    // ---------- 3. Designer submits work → watermark preview ----------
    public async Task<Result<ContractDto>> SubmitAsync(Guid designerId, Guid contractId, DeliverableFile file, CancellationToken ct)
    {
        var c = await db.Set<Contract>().FirstOrDefaultAsync(x => x.Id == contractId, ct);
        if (c is null) return Error.NotFound("Bitim");
        if (c.DesignerId != designerId) return Error.Forbidden();
        if (c.Status is not (ContractStatus.Funded or ContractStatus.Submitted))
            return Error.Conflict("not_funded", "Ishni faqat to'langan (Funded) bitimga topshirish mumkin");
        if (file.Length is <= 0 or > MaxDeliverableBytes) return Error.Validation("file_too_large", "Fayl hajmi 50 MB dan oshmasin");

        using var buffer = new MemoryStream();
        await file.Content.CopyToAsync(buffer, ct);
        var ext = System.IO.Path.GetExtension(file.FileName) is { Length: > 0 and <= 6 } e ? e.ToLowerInvariant() : ".bin";
        var version = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var originalKey = $"contracts/{c.Id:N}/{version}/original{ext}";
        var previewKey = $"contracts/{c.Id:N}/{version}/preview.jpg";

        buffer.Position = 0;
        await storage.UploadAsync(Buckets.PrivateDeliverables, originalKey, buffer, file.ContentType, ct);
        buffer.Position = 0;
        await using (var preview = await watermark.CreatePreviewAsync(buffer, file.ContentType, file.FileName, ct))
            await storage.UploadAsync(Buckets.PublicPreviews, previewKey, preview, "image/jpeg", ct);

        var r = c.Submit(previewKey, storage.GetPublicUrl(Buckets.PublicPreviews, previewKey), originalKey,
            System.IO.Path.GetFileName(file.FileName), file.ContentType, DateTime.UtcNow);
        if (r.IsFailure) return r.Error!;
        await db.SaveChangesAsync(ct);
        return await GetAsync(c.Id, designerId, false, ct);
    }

    // ---------- 4. Client approves → release escrow ----------
    public async Task<Result<ContractDto>> ApproveAsync(Guid clientId, Guid contractId, CancellationToken ct)
    {
        var c = await db.Set<Contract>().FirstOrDefaultAsync(x => x.Id == contractId, ct);
        if (c is null) return Error.NotFound("Bitim");
        if (c.ClientId != clientId) return Error.Forbidden();
        if (c.Status != ContractStatus.Submitted) return Error.Conflict("not_submitted", "Ish hali topshirilmagan");
        var r = await ReleaseAsync(c, ct);
        if (r.IsFailure) return r.Error!;
        await db.SaveChangesAsync(ct);
        return await GetAsync(c.Id, clientId, false, ct);
    }

    /// <summary>
    /// Releases escrow: applies the commission strategy (PRO 5% / Standard 10%), moves the contract to Approved and publishes
    /// ContractApprovedEvent (observers credit the balance, add Verified Work, complete the order). Caller saves.
    /// </summary>
    private async Task<Result> ReleaseAsync(Contract c, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var designer = await db.Set<DesignerProfile>().FirstAsync(d => d.UserId == c.DesignerId, ct);
        var breakdown = commission.Calculate(c.TotalAmount, designer, now);
        var r = c.Approve(breakdown.Percent, breakdown.Commission, breakdown.DesignerNet, now);
        if (r.IsFailure) return r;

        var order = await db.Set<Order>().FirstAsync(o => o.Id == c.OrderId, ct);
        var portfolioImage = await CreateVerifiedThumbnailAsync(c, ct) ?? c.WatermarkedPreviewUrl;

        await publisher.Publish(new ContractApprovedEvent(c.Id, c.OrderId, c.ClientId, c.DesignerId, c.TotalAmount,
            c.CommissionPercent, c.CommissionAmount, c.DesignerNetAmount, order.Title, portfolioImage, order.Tags), ct);
        return Result.Success();
    }

    private async Task<string?> CreateVerifiedThumbnailAsync(Contract c, CancellationToken ct)
    {
        if (c.OriginalDeliverableUrl is null || c.DeliverableContentType is null) return null;
        try
        {
            await using var original = await storage.DownloadAsync(Buckets.PrivateDeliverables, c.OriginalDeliverableUrl, ct);
            await using var thumb = await watermark.CreateThumbnailAsync(original, c.DeliverableContentType, ct);
            if (thumb is null) return null;
            var key = $"verified/{c.DesignerId:N}/{c.Id:N}.jpg";
            await storage.UploadAsync(Buckets.PublicPreviews, key, thumb, "image/jpeg", ct);
            return storage.GetPublicUrl(Buckets.PublicPreviews, key);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not create verified-work thumbnail for contract {ContractId}", c.Id);
            return null;
        }
    }

    // ---------- Hangfire: auto-approve after 5 days of client silence ----------
    public async Task<int> AutoReleaseDueAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var due = await db.Set<Contract>()
            .Where(c => c.Status == ContractStatus.Submitted && c.AutoReleaseAt != null && c.AutoReleaseAt <= now)
            .ToListAsync(ct);
        foreach (var c in due)
        {
            var r = await ReleaseAsync(c, ct);
            if (r.IsSuccess) logger.LogInformation("Auto-released contract {ContractId}", c.Id);
        }
        if (due.Count > 0) await db.SaveChangesAsync(ct);
        return due.Count;
    }

    // ---------- 5. Disputes ----------
    public async Task<Result<DisputeDto>> OpenDisputeAsync(Guid userId, Guid contractId, OpenDisputeRequest req, CancellationToken ct)
    {
        var c = await db.Set<Contract>().FirstOrDefaultAsync(x => x.Id == contractId, ct);
        if (c is null) return Error.NotFound("Bitim");
        if (!c.IsParticipant(userId)) return Error.Forbidden();
        if (string.IsNullOrWhiteSpace(req.Reason) || req.Reason.Trim().Length < 10)
            return Error.Validation("reason_required", "Nizo sababini batafsil yozing (kamida 10 belgi)");
        var r = c.TransitionTo(ContractStatus.Disputed);
        if (r.IsFailure) return r.Error!;

        c.AutoReleaseAt = null;
        var dispute = new Dispute { ContractId = c.Id, OpenedByUserId = userId, Reason = req.Reason.Trim() };
        db.Add(dispute);
        await db.SaveChangesAsync(ct);
        return (await MapDisputesAsync(db.Set<Dispute>().Where(d => d.Id == dispute.Id), ct))[0];
    }

    public async Task<Result<ContractDto>> ResolveDisputeAsync(Guid adminId, Guid disputeId, ResolveDisputeRequest req, CancellationToken ct)
    {
        var dispute = await db.Set<Dispute>().Include(d => d.Contract).FirstOrDefaultAsync(d => d.Id == disputeId, ct);
        if (dispute is null) return Error.NotFound("Nizo");
        if (dispute.Status != DisputeStatus.Open) return Error.Conflict("already_resolved", "Nizo allaqachon hal qilingan");

        var c = dispute.Contract;
        var decision = req.Decision?.Trim().ToLowerInvariant();
        if (decision is "designer" or "release")
        {
            var r = await ReleaseAsync(c, ct);
            if (r.IsFailure) return r.Error!;
            dispute.Status = DisputeStatus.ResolvedForDesigner;
        }
        else if (decision is "client" or "refund")
        {
            var r = c.TransitionTo(ContractStatus.Refunded);
            if (r.IsFailure) return r.Error!;
            c.RefundedAt = DateTime.UtcNow;
            dispute.Status = DisputeStatus.ResolvedForClient;
            await publisher.Publish(new ContractRefundedEvent(c.Id, c.OrderId, c.ClientId, c.TotalAmount), ct);
        }
        else return Error.Validation("invalid_decision", "Qaror: 'designer' (dizaynerga o'tkazish) yoki 'client' (mijozga qaytarish)");

        dispute.AdminNote = req.AdminNote?.Trim();
        dispute.ResolvedByAdminId = adminId;
        dispute.ResolvedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return await GetAsync(c.Id, adminId, true, ct);
    }

    // ---------- Original file: presigned link only after approval ----------
    public async Task<Result<DeliverableLinkDto>> GetDeliverableLinkAsync(Guid userId, bool isAdmin, Guid contractId, CancellationToken ct)
    {
        var c = await db.Set<Contract>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == contractId, ct);
        if (c is null) return Error.NotFound("Bitim");
        if (!c.IsParticipant(userId) && !isAdmin) return Error.Forbidden();
        if (c.OriginalDeliverableUrl is null) return Error.NotFound("Topshirilgan fayl");
        // Admin may inspect the original while resolving a dispute; the designer always owns their file.
        var allowed = isAdmin || userId == c.DesignerId || c.Status == ContractStatus.Approved;
        if (!allowed) return Error.Forbidden("Asl fayl faqat ish tasdiqlangandan keyin ochiladi");

        var url = await storage.GetPresignedUrlAsync(Buckets.PrivateDeliverables, c.OriginalDeliverableUrl, DownloadLinkTtl, ct);
        return new DeliverableLinkDto(url, c.DeliverableFileName ?? "deliverable", DateTime.UtcNow.Add(DownloadLinkTtl));
    }

    // ---------- Queries ----------
    public async Task<Result<ContractDto>> GetAsync(Guid id, Guid viewerId, bool isAdmin, CancellationToken ct)
    {
        var list = await MapAsync(db.Set<Contract>().Where(c => c.Id == id), ct);
        if (list.Count == 0) return Error.NotFound("Bitim");
        var dto = list[0];
        if (!isAdmin && dto.ClientId != viewerId && dto.DesignerId != viewerId) return Error.Forbidden();
        return dto;
    }

    public Task<List<ContractDto>> GetMineAsync(Guid userId, CancellationToken ct) =>
        MapAsync(db.Set<Contract>().Where(c => c.ClientId == userId || c.DesignerId == userId).OrderByDescending(c => c.CreatedAt), ct);

    public Task<List<DisputeDto>> GetDisputesAsync(bool onlyOpen, CancellationToken ct) =>
        MapDisputesAsync(db.Set<Dispute>().Where(d => !onlyOpen || d.Status == DisputeStatus.Open).OrderByDescending(d => d.CreatedAt), ct);

    private async Task<List<ContractDto>> MapAsync(IQueryable<Contract> q, CancellationToken ct)
    {
        var contracts = await q.AsNoTracking().ToListAsync(ct);
        if (contracts.Count == 0) return [];
        var ids = contracts.Select(c => c.Id).ToList();
        var orderIds = contracts.Select(c => c.OrderId).ToList();
        var userIds = contracts.SelectMany(c => new[] { c.ClientId, c.DesignerId }).Distinct().ToList();
        var titles = await db.Set<Order>().Where(o => orderIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.Title, ct);
        var names = await db.Set<User>().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        var disputes = (await MapDisputesAsync(db.Set<Dispute>().Where(d => ids.Contains(d.ContractId)).OrderByDescending(d => d.CreatedAt), ct))
            .GroupBy(d => d.ContractId).ToDictionary(g => g.Key, g => g.First());

        return contracts.Select(c => new ContractDto(c.Id, c.OrderId, titles.GetValueOrDefault(c.OrderId, ""), c.ProposalId, c.ClientId,
            names.GetValueOrDefault(c.ClientId, ""), c.DesignerId, names.GetValueOrDefault(c.DesignerId, ""), c.TotalAmount,
            c.CommissionPercent, c.CommissionAmount, c.DesignerNetAmount, c.Status.ToString(), c.WatermarkedPreviewUrl,
            c.OriginalDeliverableUrl is not null, c.DeliverableFileName, c.FundedAt, c.SubmittedAt, c.AutoReleaseAt, c.ApprovedAt,
            c.CreatedAt, disputes.GetValueOrDefault(c.Id))).ToList();
    }

    private async Task<List<DisputeDto>> MapDisputesAsync(IQueryable<Dispute> q, CancellationToken ct)
    {
        var rows = await q.AsNoTracking()
            .Select(d => new { D = d, Name = db.Set<User>().Where(u => u.Id == d.OpenedByUserId).Select(u => u.FullName).FirstOrDefault() })
            .ToListAsync(ct);
        return rows.Select(r => new DisputeDto(r.D.Id, r.D.ContractId, r.D.OpenedByUserId, r.Name ?? "", r.D.Reason, r.D.Status.ToString(),
            r.D.AdminNote, r.D.CreatedAt, r.D.ResolvedAt)).ToList();
    }
}
