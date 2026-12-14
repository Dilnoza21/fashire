using Fashire.Modules.Billing.Domain;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Identity.Domain;
using Fashire.Shared.Events;
using Fashire.Shared.Payments;
using Fashire.Shared.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Billing.Services;

public sealed record PayRequest(string? Provider);
public sealed record WithdrawRequest(decimal Amount, string? CardMask);
public sealed record PaymentResultDto(Guid TransactionId, string Status, string Provider, decimal Amount, string Purpose, string? CheckoutUrl, bool Sandbox);
public sealed record TransactionDto(Guid Id, string Type, string Status, string Provider, decimal Amount, Guid? ContractId, Guid? ReferenceId, DateTime CreatedAt, DateTime? CompletedAt);
public sealed record PricingDto(decimal ProMonthly, decimal TopOrder7Days, decimal DesignerBoost7Days, decimal StandardCommissionPercent,
    decimal ProCommissionPercent, int FreeMonthlyProposals, int AutoReleaseDays, bool PaymentsSandbox);

/// <summary>
/// Single entry point for all money-in flows. Creates a pending Transaction, asks the gateway adapter for a checkout,
/// and – when the payment is confirmed (instantly in sandbox, via webhook in production) – publishes PaymentCompletedEvent.
/// </summary>
public sealed class BillingService(DbContext db, PaymentGatewayResolver gateways, IPublisher publisher)
{
    /// <summary>Starts a payment. Does NOT call SaveChanges when <paramref name="save"/> is false (caller owns the unit of work).</summary>
    public async Task<Result<PaymentResultDto>> StartPaymentAsync(Guid userId, PaymentPurpose purpose, decimal amount, string? provider,
        Guid? referenceId, Guid? contractId, CancellationToken ct, bool save = true)
    {
        if (amount <= 0) return Error.Validation("invalid_amount", "To'lov summasi noto'g'ri");
        var gateway = gateways.Resolve(provider);
        if (gateway is null) return Error.Validation("invalid_provider", "To'lov tizimi: payme yoki click");

        var tx = new Transaction
        {
            UserId = userId, Type = Transaction.TypeOf(purpose), Amount = amount, Provider = gateway.ProviderName,
            ReferenceId = referenceId, ContractId = contractId,
        };
        db.Add(tx);

        var checkout = await gateway.CreateCheckoutAsync(tx, ct);
        tx.CheckoutUrl = checkout.CheckoutUrl;
        if (checkout.CompletedImmediately)
            await CompleteAsync(tx, checkout.ExternalId, ct);

        if (save) await db.SaveChangesAsync(ct);
        return new PaymentResultDto(tx.Id, tx.Status.ToString(), tx.Provider, tx.Amount, purpose.ToString(), tx.CheckoutUrl, gateway.IsSandbox);
    }

    /// <summary>Webhook entry point. Idempotent: a repeated notification for the same transaction is a no-op.</summary>
    public async Task<Result<PaymentResultDto>> ConfirmFromWebhookAsync(Guid transactionId, string externalId, bool success, CancellationToken ct)
    {
        var tx = await db.Set<Transaction>().FirstOrDefaultAsync(t => t.Id == transactionId, ct);
        if (tx is null) return Error.NotFound("Tranzaksiya");
        var purpose = Transaction.PurposeOf(tx.Type);
        if (purpose is null) return Error.Validation("not_payable", "Bu tranzaksiya to'lov emas");

        if (tx.Status == TransactionStatus.Pending)
        {
            if (success) await CompleteAsync(tx, externalId, ct);
            else tx.Status = TransactionStatus.Failed;
            await db.SaveChangesAsync(ct);
        }
        return new PaymentResultDto(tx.Id, tx.Status.ToString(), tx.Provider, tx.Amount, purpose.Value.ToString(), tx.CheckoutUrl, false);
    }

    private async Task CompleteAsync(Transaction tx, string? externalId, CancellationToken ct)
    {
        if (!tx.MarkCompleted(externalId, DateTime.UtcNow)) return;
        await publisher.Publish(new PaymentCompletedEvent(tx.Id, tx.UserId, Transaction.PurposeOf(tx.Type)!.Value, tx.ReferenceId, tx.Amount, tx.Provider), ct);
    }

    public async Task<Result<PaymentResultDto>> SubscribeProAsync(Guid designerId, string? provider, CancellationToken ct)
    {
        if (!await db.Set<DesignerProfile>().AnyAsync(p => p.UserId == designerId, ct)) return Error.Forbidden("Faqat dizaynerlar uchun");
        return await StartPaymentAsync(designerId, PaymentPurpose.ProSubscription, Prices.ProMonthly, provider, designerId, null, ct);
    }

    public async Task<Result<PaymentResultDto>> BoostDesignerAsync(Guid designerId, string? provider, CancellationToken ct)
    {
        if (!await db.Set<DesignerProfile>().AnyAsync(p => p.UserId == designerId, ct)) return Error.Forbidden("Faqat dizaynerlar uchun");
        return await StartPaymentAsync(designerId, PaymentPurpose.DesignerBoost, Prices.DesignerBoost7Days, provider, designerId, null, ct);
    }

    /// <summary>Sandbox payout of the designer's available balance to a card.</summary>
    public async Task<Result<TransactionDto>> WithdrawAsync(Guid designerId, WithdrawRequest req, CancellationToken ct)
    {
        var profile = await db.Set<DesignerProfile>().FirstOrDefaultAsync(p => p.UserId == designerId, ct);
        if (profile is null) return Error.Forbidden("Faqat dizaynerlar uchun");
        if (req.Amount <= 0) return Error.Validation("invalid_amount", "Summa noto'g'ri");
        if (req.Amount > profile.AvailableBalance) return Error.Validation("insufficient_balance", "Balans yetarli emas");

        profile.AvailableBalance -= req.Amount;
        var tx = Transaction.Ledger(designerId, TransactionType.Withdrawal, req.Amount, null, DateTime.UtcNow);
        tx.ExternalId = $"payout_sbx_{tx.Id:N}";
        db.Add(tx);
        await db.SaveChangesAsync(ct);
        return ToDto(tx);
    }

    public async Task<List<TransactionDto>> GetMyTransactionsAsync(Guid userId, CancellationToken ct) =>
        (await db.Set<Transaction>().AsNoTracking().Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).Take(200).ToListAsync(ct))
        .Select(ToDto).ToList();

    public PricingDto GetPricing() => new(Prices.ProMonthly, Prices.TopOrder7Days, Prices.DesignerBoost7Days, 10m, 5m,
        Prices.FreeMonthlyProposals, Prices.AutoReleaseDays, gateways.Resolve("payme")?.IsSandbox ?? true);

    public static TransactionDto ToDto(Transaction t) =>
        new(t.Id, t.Type.ToString(), t.Status.ToString(), t.Provider, t.Amount, t.ContractId, t.ReferenceId, t.CreatedAt, t.CompletedAt);
}
