using MediatR;

namespace Fashire.Shared.Events;

/// <summary>
/// Raised when an escrow contract is approved (by the client, the auto-release job or an admin).
/// Observers: Billing (balance + commission ledger), Portfolio (verified work), Jobs (order completed).
/// All handlers run inside the same DbContext unit of work; the publisher saves once afterwards.
/// </summary>
public sealed record ContractApprovedEvent(
    Guid ContractId,
    Guid OrderId,
    Guid ClientId,
    Guid DesignerId,
    decimal TotalAmount,
    decimal CommissionPercent,
    decimal CommissionAmount,
    decimal DesignerNetAmount,
    string OrderTitle,
    string? PreviewUrl,
    IReadOnlyList<string> Tags,
    long? PerceptualHash = null) : INotification;

/// <summary>Raised when an escrow contract is refunded to the client (dispute resolved for client).</summary>
public sealed record ContractRefundedEvent(Guid ContractId, Guid OrderId, Guid ClientId, decimal Amount) : INotification;

/// <summary>
/// Raised when a payment (sandbox or real webhook) is confirmed. Each module reacts to its own purpose:
/// Contracts → fund escrow, Jobs → urgent/top order, Billing → PRO subscription / designer boost.
/// </summary>
public sealed record PaymentCompletedEvent(
    Guid TransactionId,
    Guid UserId,
    PaymentPurpose Purpose,
    Guid? ReferenceId,
    decimal Amount,
    string Provider,
    int? DurationDays) : INotification;

public enum PaymentPurpose { EscrowDeposit, ProSubscription, TopOrderBoost, DesignerBoost }
