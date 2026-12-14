namespace Fashire.Shared.Realtime;

/// <summary>Pushes server events to connected users (implemented with SignalR in Host.Api).</summary>
public interface IRealtimeNotifier
{
    Task NotifyUsersAsync(IEnumerable<Guid> userIds, string eventName, object payload, CancellationToken ct = default);
}

public static class RealtimeEvents
{
    /// <summary>Contract changed (funded, submitted, preview ready, approved, disputed, refunded). Payload: ContractDto.</summary>
    public const string ContractUpdated = "ContractUpdated";
    /// <summary>Portfolio item AI tagging finished. Payload: PortfolioItemDto.</summary>
    public const string PortfolioItemUpdated = "PortfolioItemUpdated";
    /// <summary>A payment was confirmed. Payload: { transactionId, purpose, amount, provider }.</summary>
    public const string PaymentCompleted = "PaymentCompleted";
}
