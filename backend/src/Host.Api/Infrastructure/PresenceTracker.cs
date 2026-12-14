using StackExchange.Redis;

namespace Fashire.Host.Api.Infrastructure;

/// <summary>
/// SignalR connection state in Redis (TZ 4.5): connection count per user, shared by all API instances.
/// A user is online while they have at least one open hub connection.
/// </summary>
public sealed class PresenceTracker(IConnectionMultiplexer redis)
{
    private const string Key = "fashire:presence";
    private IDatabase Db => redis.GetDatabase();

    public async Task ConnectedAsync(Guid userId) => await Db.HashIncrementAsync(Key, userId.ToString());

    public async Task DisconnectedAsync(Guid userId)
    {
        var left = await Db.HashDecrementAsync(Key, userId.ToString());
        if (left <= 0) await Db.HashDeleteAsync(Key, userId.ToString());
    }

    public async Task<Dictionary<Guid, bool>> GetAsync(IReadOnlyCollection<Guid> userIds)
    {
        if (userIds.Count == 0) return [];
        var values = await Db.HashGetAsync(Key, userIds.Select(u => (RedisValue)u.ToString()).ToArray());
        return userIds.Zip(values).ToDictionary(x => x.First, x => x.Second.HasValue && (long)x.Second > 0);
    }

    /// <summary>Single-instance deployments: connections cannot survive a restart, so stale counters are cleared on startup.</summary>
    public Task ResetAsync() => Db.KeyDeleteAsync(Key);
}
