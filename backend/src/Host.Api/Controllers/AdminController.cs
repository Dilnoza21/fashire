using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Billing.Domain;
using Fashire.Modules.Chat.Services;
using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Contracts.Services;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
[Tags("7. Admin")]
public sealed class AdminController(DbContext db, ContractService contracts, ChatService chat, ICurrentUser me) : ControllerBase
{
    public sealed record FinanceStats(decimal EscrowTurnover, decimal EscrowHeld, decimal CommissionRevenue, decimal ProRevenue,
        decimal TopOrderRevenue, decimal DesignerBoostRevenue, decimal TotalPlatformRevenue, decimal PaidOutToDesigners, decimal Refunded);

    public sealed record AdminStats(FinanceStats Finance, Dictionary<string, int> UsersByRole, Dictionary<string, int> OrdersByStatus,
        Dictionary<string, int> ContractsByStatus, int OpenDisputes, int BlockedMessages, int ActiveProDesigners);

    /// <summary>Finance cards: escrow turnover, commission income, PRO and advertising revenue.</summary>
    [HttpGet("stats")]
    public async Task<AdminStats> Stats(CancellationToken ct)
    {
        var sums = await db.Set<Transaction>().Where(t => t.Status == TransactionStatus.Completed)
            .GroupBy(t => t.Type).Select(g => new { g.Key, Sum = g.Sum(t => t.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
        decimal S(TransactionType t) => sums.GetValueOrDefault(t);

        var held = await db.Set<Contract>()
            .Where(c => c.Status == ContractStatus.Funded || c.Status == ContractStatus.Submitted || c.Status == ContractStatus.Disputed)
            .SumAsync(c => (decimal?)c.TotalAmount, ct) ?? 0;

        var finance = new FinanceStats(S(TransactionType.EscrowDeposit), held, S(TransactionType.CommissionFee), S(TransactionType.ProSubscription),
            S(TransactionType.TopOrderBoost), S(TransactionType.DesignerBoost),
            S(TransactionType.CommissionFee) + S(TransactionType.ProSubscription) + S(TransactionType.TopOrderBoost) + S(TransactionType.DesignerBoost),
            S(TransactionType.EscrowRelease), S(TransactionType.EscrowRefund));

        var now = DateTime.UtcNow;
        return new AdminStats(finance,
            await db.Set<User>().GroupBy(u => u.Role).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key.ToString(), x => x.C, ct),
            await db.Set<Order>().GroupBy(o => o.Status).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key.ToString(), x => x.C, ct),
            await db.Set<Contract>().GroupBy(c => c.Status).Select(g => new { g.Key, C = g.Count() }).ToDictionaryAsync(x => x.Key.ToString(), x => x.C, ct),
            await db.Set<Dispute>().CountAsync(d => d.Status == DisputeStatus.Open, ct),
            await db.Set<Fashire.Modules.Chat.Domain.ChatMessage>().CountAsync(m => m.IsBlocked, ct),
            await db.Set<DesignerProfile>().CountAsync(p => p.IsPro && (p.ProExpiresAt == null || p.ProExpiresAt > now), ct));
    }

    [HttpGet("disputes")]
    public Task<List<DisputeDto>> Disputes([FromQuery] bool onlyOpen = false, CancellationToken ct = default) => contracts.GetDisputesAsync(onlyOpen, ct);

    /// <summary>Everything the admin needs to decide: contract, full chat history (including blocked messages) and file links.</summary>
    [HttpGet("disputes/{id:guid}")]
    public async Task<ActionResult> DisputeDetails(Guid id, CancellationToken ct)
    {
        var dispute = await db.Set<Dispute>().AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);
        if (dispute is null) return NotFound();
        var contract = await contracts.GetAsync(dispute.ContractId, me.Id, true, ct);
        var messages = await chat.GetConversationAsync(me.Id, true, contract.Value!.OrderId, contract.Value.DesignerId, ct);
        var original = await contracts.GetDeliverableLinkAsync(me.Id, true, dispute.ContractId, ct);
        var all = await contracts.GetDisputesAsync(false, ct);
        return Ok(new
        {
            dispute = all.First(d => d.Id == id),
            contract = contract.Value,
            messages = messages.Value,
            originalFile = original.IsSuccess ? original.Value : null,
        });
    }

    /// <summary>decision: "designer" (release escrow to designer → Approved) or "client" (refund → Refunded).</summary>
    [HttpPost("disputes/{id:guid}/resolve")]
    public async Task<ActionResult> Resolve(Guid id, ResolveDisputeRequest req, CancellationToken ct) =>
        (await contracts.ResolveDisputeAsync(me.Id, id, req, ct)).ToActionResult();

    /// <summary>Anti-Leak journal: every blocked message with the sender's violation count.</summary>
    [HttpGet("blocked-messages")]
    public Task<List<BlockedMessageDto>> BlockedMessages([FromQuery] int take = 100, CancellationToken ct = default) =>
        chat.GetBlockedJournalAsync(Math.Clamp(take, 1, 500), ct);

    [HttpGet("users")]
    public async Task<ActionResult> Users(CancellationToken ct) =>
        Ok(await db.Set<User>().AsNoTracking().Include(u => u.DesignerProfile).OrderBy(u => u.CreatedAt)
            .Select(u => new { u.Id, u.PhoneNumber, u.FullName, Role = u.Role.ToString(), u.ViolationCount, u.IsChatMutedUntil, u.CreatedAt,
                IsPro = u.DesignerProfile != null && u.DesignerProfile.IsPro, Balance = u.DesignerProfile != null ? u.DesignerProfile.AvailableBalance : 0 })
            .ToListAsync(ct));

    /// <summary>Lifts a chat mute early and resets the Anti-Leak violation counter.</summary>
    [HttpPost("users/{id:guid}/unmute")]
    public async Task<ActionResult> Unmute(Guid id, CancellationToken ct)
    {
        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null) return NotFound();
        user.IsChatMutedUntil = null;
        user.ViolationCount = 0;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
