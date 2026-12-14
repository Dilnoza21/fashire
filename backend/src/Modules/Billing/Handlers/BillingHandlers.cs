using Fashire.Modules.Billing.Domain;
using Fashire.Modules.Identity.Domain;
using Fashire.Shared.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Billing.Handlers;

/// <summary>Applies PRO subscription and designer boost once the payment is confirmed.</summary>
public sealed class ApplyDesignerPurchaseHandler(DbContext db) : INotificationHandler<PaymentCompletedEvent>
{
    public async Task Handle(PaymentCompletedEvent e, CancellationToken ct)
    {
        if (e.Purpose is not (PaymentPurpose.ProSubscription or PaymentPurpose.DesignerBoost)) return;
        var profile = await db.Set<DesignerProfile>().FirstOrDefaultAsync(p => p.UserId == e.UserId, ct);
        if (profile is null) return;
        if (e.Purpose == PaymentPurpose.ProSubscription) profile.ActivatePro(DateTime.UtcNow);
        else profile.Promote(DateTime.UtcNow, e.DurationDays ?? Fashire.Shared.Payments.Prices.BoostDurationDays);
    }
}

/// <summary>Observer: escrow released → credit designer net amount and record the platform commission.</summary>
public sealed class ReleaseEscrowToDesignerHandler(DbContext db) : INotificationHandler<ContractApprovedEvent>
{
    public async Task Handle(ContractApprovedEvent e, CancellationToken ct)
    {
        var profile = await db.Set<DesignerProfile>().FirstAsync(p => p.UserId == e.DesignerId, ct);
        profile.AvailableBalance += e.DesignerNetAmount;
        var now = DateTime.UtcNow;
        db.Add(Transaction.Ledger(e.DesignerId, TransactionType.EscrowRelease, e.DesignerNetAmount, e.ContractId, now));
        db.Add(Transaction.Ledger(e.DesignerId, TransactionType.CommissionFee, e.CommissionAmount, e.ContractId, now));
    }
}

public sealed class RefundEscrowHandler(DbContext db) : INotificationHandler<ContractRefundedEvent>
{
    public Task Handle(ContractRefundedEvent e, CancellationToken ct)
    {
        var tx = Transaction.Ledger(e.ClientId, TransactionType.EscrowRefund, e.Amount, e.ContractId, DateTime.UtcNow);
        tx.ExternalId = $"refund_sbx_{tx.Id:N}";
        db.Add(tx);
        return Task.CompletedTask;
    }
}
