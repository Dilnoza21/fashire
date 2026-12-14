using Fashire.Modules.Contracts.Domain;
using Fashire.Shared.Events;
using Fashire.Shared.Realtime;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Contracts.Handlers;

/// <summary>Escrow payment confirmed → contract becomes Funded (money is frozen on the platform).</summary>
public sealed class FundEscrowHandler(DbContext db, IRealtimeNotifier realtime) : INotificationHandler<PaymentCompletedEvent>
{
    public async Task Handle(PaymentCompletedEvent e, CancellationToken ct)
    {
        if (e.Purpose != PaymentPurpose.EscrowDeposit || e.ReferenceId is null) return;
        var contract = await db.Set<Contract>().FindAsync([e.ReferenceId.Value], ct);
        if (contract is not { Status: ContractStatus.AwaitingFunding }) return;
        contract.Fund(DateTime.UtcNow);
        // Delivered after the unit of work is saved (the notifier defers while the DbContext has pending changes).
        await realtime.NotifyUsersAsync([contract.ClientId, contract.DesignerId], RealtimeEvents.ContractUpdated,
            new { contractId = contract.Id, orderId = contract.OrderId, status = contract.Status.ToString(), previewStatus = contract.PreviewStatus.ToString() }, ct);
    }
}
