using Fashire.Modules.Jobs.Domain;
using Fashire.Shared.Events;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Jobs.Handlers;

public sealed class TopOrderPaidHandler(DbContext db) : INotificationHandler<PaymentCompletedEvent>
{
    public async Task Handle(PaymentCompletedEvent e, CancellationToken ct)
    {
        if (e.Purpose != PaymentPurpose.TopOrderBoost || e.ReferenceId is null) return;
        // FindAsync also sees an order that was added in the same unit of work (create + pay in one request).
        var order = await db.Set<Order>().FindAsync([e.ReferenceId.Value], ct);
        order?.MakeUrgentTop(DateTime.UtcNow, e.DurationDays ?? Fashire.Shared.Payments.Prices.BoostDurationDays);
    }
}

public sealed class CompleteOrderOnApprovalHandler(DbContext db) : INotificationHandler<ContractApprovedEvent>
{
    public async Task Handle(ContractApprovedEvent e, CancellationToken ct)
    {
        var order = await db.Set<Order>().FindAsync([e.OrderId], ct);
        if (order is not null) order.Status = OrderStatus.Completed;
    }
}

public sealed class CancelOrderOnRefundHandler(DbContext db) : INotificationHandler<ContractRefundedEvent>
{
    public async Task Handle(ContractRefundedEvent e, CancellationToken ct)
    {
        var order = await db.Set<Order>().FindAsync([e.OrderId], ct);
        if (order is not null) order.Status = OrderStatus.Cancelled;
    }
}
