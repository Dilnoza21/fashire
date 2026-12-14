using Fashire.Shared.Domain;
using Fashire.Shared.Payments;
using Fashire.Shared.Results;

namespace Fashire.Modules.Contracts.Domain;

public enum ContractStatus { AwaitingFunding, Funded, Submitted, Approved, Disputed, Refunded }
public enum DisputeStatus { Open, ResolvedForDesigner, ResolvedForClient }
/// <summary>The watermarked preview is produced by a Hangfire job after upload (TZ 4.3).</summary>
public enum PreviewStatus { None, Processing, Ready, Failed }

/// <summary>State pattern (transition table) for the escrow lifecycle.</summary>
public static class EscrowStateMachine
{
    private static readonly Dictionary<ContractStatus, ContractStatus[]> Allowed = new()
    {
        [ContractStatus.AwaitingFunding] = [ContractStatus.Funded],
        [ContractStatus.Funded] = [ContractStatus.Submitted, ContractStatus.Disputed],
        [ContractStatus.Submitted] = [ContractStatus.Submitted, ContractStatus.Approved, ContractStatus.Disputed],
        [ContractStatus.Disputed] = [ContractStatus.Approved, ContractStatus.Refunded],
        [ContractStatus.Approved] = [],
        [ContractStatus.Refunded] = [],
    };

    public static bool CanTransition(ContractStatus from, ContractStatus to) => Allowed[from].Contains(to);
}

public class Contract : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid ProposalId { get; set; }
    public Guid ClientId { get; set; }
    public Guid DesignerId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal CommissionPercent { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal DesignerNetAmount { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.AwaitingFunding;

    public PreviewStatus PreviewStatus { get; set; } = PreviewStatus.None;
    /// <summary>64-bit perceptual hash (dHash) of the delivered image; null for non-image files.</summary>
    public long? DeliverableHash { get; set; }
    /// <summary>Set when the deliverable looks like another designer's work (<c>OriginalityWarning</c> JSON). Informational, never blocks.</summary>
    public string? OriginalityWarningJson { get; set; }
    public string? WatermarkedPreviewUrl { get; set; }
    public string? WatermarkedPreviewKey { get; set; }
    /// <summary>Object key in the private bucket. Never exposed directly – only as a presigned URL after approval.</summary>
    public string? OriginalDeliverableUrl { get; set; }
    public string? DeliverableFileName { get; set; }
    public string? DeliverableContentType { get; set; }

    public DateTime? FundedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? AutoReleaseAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? RefundedAt { get; set; }

    public Result TransitionTo(ContractStatus to)
    {
        if (!EscrowStateMachine.CanTransition(Status, to))
            return Error.Conflict("invalid_state", $"Bitim holati {Status} → {to} ga o'tishi mumkin emas");
        Status = to;
        return Result.Success();
    }

    public Result Fund(DateTime now)
    {
        var r = TransitionTo(ContractStatus.Funded);
        if (r.IsSuccess) FundedAt = now;
        return r;
    }

    /// <summary>Original stored; preview generation is pending. The 5-day auto-release clock starts when the preview is ready.</summary>
    public Result Submit(string originalKey, string fileName, string contentType, DateTime now)
    {
        var r = TransitionTo(ContractStatus.Submitted);
        if (r.IsFailure) return r;
        OriginalDeliverableUrl = originalKey;
        DeliverableFileName = fileName;
        DeliverableContentType = contentType;
        WatermarkedPreviewKey = null;
        WatermarkedPreviewUrl = null;
        DeliverableHash = null;
        OriginalityWarningJson = null;
        PreviewStatus = PreviewStatus.Processing;
        SubmittedAt = now;
        AutoReleaseAt = null;
        return r;
    }

    /// <summary>Called by the watermark job. Ignored if the designer re-uploaded meanwhile (stale original).</summary>
    public bool SetPreviewReady(string forOriginalKey, string previewKey, string previewUrl, DateTime now)
    {
        if (Status != ContractStatus.Submitted || OriginalDeliverableUrl != forOriginalKey) return false;
        WatermarkedPreviewKey = previewKey;
        WatermarkedPreviewUrl = previewUrl;
        PreviewStatus = PreviewStatus.Ready;
        AutoReleaseAt = now.AddDays(Prices.AutoReleaseDays);
        return true;
    }

    public bool SetPreviewFailed(string forOriginalKey)
    {
        if (OriginalDeliverableUrl != forOriginalKey) return false;
        PreviewStatus = PreviewStatus.Failed;
        return true;
    }

    public Result Approve(decimal commissionPercent, decimal commission, decimal net, DateTime now)
    {
        var r = TransitionTo(ContractStatus.Approved);
        if (r.IsFailure) return r;
        CommissionPercent = commissionPercent;
        CommissionAmount = commission;
        DesignerNetAmount = net;
        ApprovedAt = now;
        AutoReleaseAt = null;
        return r;
    }

    public bool IsParticipant(Guid userId) => userId == ClientId || userId == DesignerId;
}

/// <summary>Client's rating of the designer after an approved contract (one per contract).</summary>
public class Review : BaseEntity
{
    public Guid ContractId { get; set; }
    public Guid DesignerId { get; set; }
    public Guid ClientId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
}

public class Dispute : BaseEntity
{
    public Guid ContractId { get; set; }
    public Contract Contract { get; set; } = default!;
    public Guid OpenedByUserId { get; set; }
    public string Reason { get; set; } = "";
    public DisputeStatus Status { get; set; } = DisputeStatus.Open;
    public string? AdminNote { get; set; }
    public Guid? ResolvedByAdminId { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
