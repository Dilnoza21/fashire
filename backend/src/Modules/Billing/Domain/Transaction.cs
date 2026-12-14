using Fashire.Shared.Domain;
using Fashire.Shared.Events;

namespace Fashire.Modules.Billing.Domain;

public enum TransactionType
{
    EscrowDeposit, EscrowRelease, CommissionFee, ProSubscription, TopOrderBoost, DesignerBoost, Withdrawal, EscrowRefund,
}

public enum TransactionStatus { Pending, Completed, Failed }

/// <summary>Money ledger row. Platform revenue = CommissionFee + ProSubscription + TopOrderBoost + DesignerBoost.</summary>
public class Transaction : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid? ContractId { get; set; }
    /// <summary>Business object the payment is for (contract, order or designer profile).</summary>
    public Guid? ReferenceId { get; set; }
    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;
    public string Provider { get; set; } = "";
    public decimal Amount { get; set; }
    public string? ExternalId { get; set; }
    public string? CheckoutUrl { get; set; }
    public DateTime? CompletedAt { get; set; }

    public static TransactionType TypeOf(PaymentPurpose p) => p switch
    {
        PaymentPurpose.EscrowDeposit => TransactionType.EscrowDeposit,
        PaymentPurpose.ProSubscription => TransactionType.ProSubscription,
        PaymentPurpose.TopOrderBoost => TransactionType.TopOrderBoost,
        PaymentPurpose.DesignerBoost => TransactionType.DesignerBoost,
        _ => throw new ArgumentOutOfRangeException(nameof(p)),
    };

    public static PaymentPurpose? PurposeOf(TransactionType t) => t switch
    {
        TransactionType.EscrowDeposit => PaymentPurpose.EscrowDeposit,
        TransactionType.ProSubscription => PaymentPurpose.ProSubscription,
        TransactionType.TopOrderBoost => PaymentPurpose.TopOrderBoost,
        TransactionType.DesignerBoost => PaymentPurpose.DesignerBoost,
        _ => null,
    };

    /// <summary>Idempotent completion: returns false if it was already completed.</summary>
    public bool MarkCompleted(string? externalId, DateTime now)
    {
        if (Status == TransactionStatus.Completed) return false;
        Status = TransactionStatus.Completed;
        ExternalId ??= externalId;
        CompletedAt = now;
        return true;
    }

    public static Transaction Ledger(Guid userId, TransactionType type, decimal amount, Guid? contractId, DateTime now) => new()
    {
        UserId = userId, Type = type, Amount = amount, ContractId = contractId, ReferenceId = contractId,
        Provider = Fashire.Shared.Payments.Providers.Internal, Status = TransactionStatus.Completed, CompletedAt = now,
    };
}
