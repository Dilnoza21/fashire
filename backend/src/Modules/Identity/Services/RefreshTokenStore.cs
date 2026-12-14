using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.Identity.Services;

/// <summary>
/// Opaque refresh tokens kept in Redis (only a SHA-256 hash is stored). Tokens are single-use: every refresh rotates them.
/// </summary>
public sealed class RefreshTokenStore(IDistributedCache cache, IOptions<JwtOptions> options)
{
    public async Task<(string token, DateTime expiresAt)> IssueAsync(Guid userId, CancellationToken ct)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        var expires = DateTime.UtcNow.AddDays(options.Value.RefreshTokenDays);
        await cache.SetStringAsync(Key(token), userId.ToString(), new DistributedCacheEntryOptions { AbsoluteExpiration = expires }, ct);
        return (token, expires);
    }

    /// <summary>Consumes the token (single use). Returns the user id, or null when unknown/expired/already used.</summary>
    public async Task<Guid?> ConsumeAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var key = Key(token);
        var value = await cache.GetStringAsync(key, ct);
        if (value is null) return null;
        await cache.RemoveAsync(key, ct);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    public Task RevokeAsync(string token, CancellationToken ct) => cache.RemoveAsync(Key(token), ct);

    private static string Key(string token) => "refresh:" + Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
