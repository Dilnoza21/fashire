using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Jobs.Services;

public sealed record SubmitProposalRequest(decimal ProposedPrice, int ProposedDays, string CoverLetter);

public sealed record ProposalDto(Guid Id, Guid OrderId, string OrderTitle, Guid DesignerId, string DesignerName, bool DesignerIsPro,
    int DesignerCompletedOrders, int DesignerSkillScore, decimal DesignerRating, decimal ProposedPrice, int ProposedDays, string CoverLetter,
    bool IsProPriority, string Status, DateTime CreatedAt);

public sealed class ProposalService(DbContext db)
{
    public async Task<Result<ProposalDto>> SubmitAsync(Guid designerId, Guid orderId, SubmitProposalRequest req, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var profile = await db.Set<DesignerProfile>().FirstOrDefaultAsync(p => p.UserId == designerId, ct);
        if (profile is null) return Error.Forbidden("Faqat dizaynerlar ariza yubora oladi");

        var order = await db.Set<Order>().FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return Error.NotFound("Buyurtma");
        if (order.Status != OrderStatus.Open) return Error.Conflict("order_not_open", "Buyurtma arizalar uchun yopiq");
        if (order.ClientId == designerId) return Error.Forbidden("O'z buyurtmangizga ariza yubora olmaysiz");
        if (await db.Set<Proposal>().AnyAsync(p => p.OrderId == orderId && p.DesignerId == designerId, ct))
            return Error.Conflict("already_applied", "Siz bu buyurtmaga allaqachon ariza yuborgansiz");

        if (req.ProposedPrice < 10_000) return Error.Validation("invalid_price", "Narx kamida 10 000 so'm");
        if (req.ProposedDays is < 1 or > 365) return Error.Validation("invalid_days", "Muddat 1-365 kun");
        if (string.IsNullOrWhiteSpace(req.CoverLetter) || req.CoverLetter.Trim().Length < 10)
            return Error.Validation("cover_letter_required", "Taklif xatini yozing (kamida 10 belgi)");

        if (!profile.CanSendProposal(now))
            return new Error("proposal_limit", "Oylik bepul arizalar limiti (5 ta) tugadi. PRO-akkauntga o'ting (49 000 so'm) — cheksiz arizalar.",
                ErrorKind.TooManyRequests);

        var proposal = new Proposal
        {
            OrderId = orderId, DesignerId = designerId, ProposedPrice = req.ProposedPrice, ProposedDays = req.ProposedDays,
            CoverLetter = req.CoverLetter.Trim(), IsProPriority = profile.IsProActive(now),
        };
        profile.RegisterProposal(now);
        db.Add(proposal);
        await db.SaveChangesAsync(ct);
        return (await MapAsync(db.Set<Proposal>().Where(p => p.Id == proposal.Id), ct))[0];
    }

    /// <summary>Proposals for a client's order: PRO designers (starred) first, then cheapest/newest.</summary>
    public async Task<Result<List<ProposalDto>>> GetForOrderAsync(Guid viewerId, bool isAdmin, Guid orderId, CancellationToken ct)
    {
        var order = await db.Set<Order>().AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return Error.NotFound("Buyurtma");
        if (order.ClientId != viewerId && !isAdmin) return Error.Forbidden();
        var q = db.Set<Proposal>().Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.IsProPriority).ThenBy(p => p.CreatedAt);
        return await MapAsync(q, ct);
    }

    public Task<List<ProposalDto>> GetMineAsync(Guid designerId, CancellationToken ct) =>
        MapAsync(db.Set<Proposal>().Where(p => p.DesignerId == designerId).OrderByDescending(p => p.CreatedAt), ct);

    public async Task<Result> RejectAsync(Guid clientId, Guid proposalId, CancellationToken ct)
    {
        var p = await db.Set<Proposal>().Include(x => x.Order).FirstOrDefaultAsync(x => x.Id == proposalId, ct);
        if (p is null) return Error.NotFound("Ariza");
        if (p.Order.ClientId != clientId) return Error.Forbidden();
        if (p.Status != ProposalStatus.Pending) return Error.Conflict("proposal_not_pending", "Ariza allaqachon ko'rib chiqilgan");
        p.Status = ProposalStatus.Rejected;
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private async Task<List<ProposalDto>> MapAsync(IQueryable<Proposal> q, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var rows = await q.AsNoTracking()
            .Select(p => new
            {
                P = p, OrderTitle = p.Order.Title,
                Designer = db.Set<DesignerProfile>().Where(d => d.UserId == p.DesignerId)
                    .Select(d => new { d.User.FullName, d.IsPro, d.ProExpiresAt, d.CompletedOrdersCount, d.SkillScore, d.Rating }).First(),
            }).ToListAsync(ct);
        return rows.Select(r => new ProposalDto(r.P.Id, r.P.OrderId, r.OrderTitle, r.P.DesignerId, r.Designer.FullName,
            r.Designer.IsPro && (r.Designer.ProExpiresAt == null || r.Designer.ProExpiresAt > now), r.Designer.CompletedOrdersCount,
            r.Designer.SkillScore, r.Designer.Rating, r.P.ProposedPrice, r.P.ProposedDays, r.P.CoverLetter, r.P.IsProPriority, r.P.Status.ToString(), r.P.CreatedAt)).ToList();
    }
}
