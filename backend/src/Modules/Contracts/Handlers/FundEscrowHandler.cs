using Fashire.Modules.Contracts.Domain;
using Fashire.Shared.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Contracts.Handlers;

/// <summary>Escrow payment confirmed → contract becomes Funded (money is frozen on the platform).</summary>
public sealed class FundEscrowHandler(DbContext db) : INotificationHandler<PaymentCompletedEvent>
{
    public async Task Handle(PaymentCompletedEvent e, CancellationToken ct)
    {
        if (e.Purpose != PaymentPurpose.EscrowDeposit || e.ReferenceId is null) return;
        var contract = await db.Set<Contract>().FindAsync([e.ReferenceId.Value], ct);
        if (contract is { Status: ContractStatus.AwaitingFunding }) contract.Fund(DateTime.UtcNow);
    }
}
