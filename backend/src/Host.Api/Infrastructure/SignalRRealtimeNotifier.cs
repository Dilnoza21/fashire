using Fashire.Host.Api.Hubs;
using Fashire.Host.Api.Persistence;
using Fashire.Shared.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace Fashire.Host.Api.Infrastructure;

/// <summary>
/// Scoped SignalR notifier. If the request's DbContext still has unsaved changes, events are buffered and sent only after
/// SaveChanges succeeds, so a client that refetches on the event never reads stale data (and nothing is sent on rollback).
/// </summary>
public sealed class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<ChatHub> _hub;
    private readonly AppDbContext _db;
    private readonly ILogger<SignalRRealtimeNotifier> _logger;
    private readonly List<(Guid[] Users, string Event, object Payload)> _pending = [];

    public SignalRRealtimeNotifier(IHubContext<ChatHub> hub, AppDbContext db, ILogger<SignalRRealtimeNotifier> logger)
    {
        _hub = hub;
        _db = db;
        _logger = logger;
        _db.SavedChanges += (_, _) => Flush();
        _db.SaveChangesFailed += (_, _) => { lock (_pending) _pending.Clear(); };
    }

    public Task NotifyUsersAsync(IEnumerable<Guid> userIds, string eventName, object payload, CancellationToken ct = default)
    {
        var users = userIds.Distinct().ToArray();
        if (_db.ChangeTracker.HasChanges())
        {
            lock (_pending) _pending.Add((users, eventName, payload));
            return Task.CompletedTask;
        }
        return SendAsync(users, eventName, payload);
    }

    private void Flush()
    {
        (Guid[], string, object)[] batch;
        lock (_pending) { batch = [.. _pending]; _pending.Clear(); }
        foreach (var (users, evt, payload) in batch) _ = SendAsync(users, evt, payload);
    }

    private async Task SendAsync(Guid[] users, string eventName, object payload)
    {
        try { await _hub.Clients.Users(users.Select(u => u.ToString())).SendAsync(eventName, payload); }
        catch (Exception ex) { _logger.LogWarning(ex, "Realtime event {Event} could not be delivered", eventName); }
    }
}
