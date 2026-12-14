using System.Security.Cryptography;
using Fashire.Modules.Identity.Sms;
using Microsoft.Extensions.Caching.Distributed;

namespace Fashire.Modules.Identity.Services;

/// <summary>Stores one-time codes in Redis (IDistributedCache) for 5 minutes with an attempt limit.</summary>
public sealed class OtpService(IDistributedCache cache, ISmsSender sms, Microsoft.Extensions.Options.IOptions<SmsOptions> options)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(30);
    private const int MaxAttempts = 5;

    public async Task<(bool ok, int retryAfterSeconds)> SendAsync(string phone, CancellationToken ct)
    {
        if (await cache.GetStringAsync(CooldownKey(phone), ct) is not null)
            return (false, (int)ResendCooldown.TotalSeconds);

        var code = sms.IsSandbox ? options.Value.SandboxCode : RandomNumberGenerator.GetInt32(10000, 100000).ToString();
        await cache.SetStringAsync(CodeKey(phone), code, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl }, ct);
        await cache.RemoveAsync(AttemptsKey(phone), ct);
        await cache.SetStringAsync(CooldownKey(phone), "1", new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ResendCooldown }, ct);
        await sms.SendAsync(phone, $"Fashire tasdiqlash kodi: {code}", ct);
        return (true, 0);
    }

    public async Task<bool> VerifyAsync(string phone, string code, CancellationToken ct)
    {
        // Sandbox mode: the fixed code always works, even without calling send-otp first (fast demos).
        if (sms.IsSandbox && code == options.Value.SandboxCode) return true;

        var attempts = int.TryParse(await cache.GetStringAsync(AttemptsKey(phone), ct), out var a) ? a : 0;
        if (attempts >= MaxAttempts) return false;

        var stored = await cache.GetStringAsync(CodeKey(phone), ct);
        if (stored is not null && CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(stored), System.Text.Encoding.UTF8.GetBytes(code ?? "")))
        {
            await cache.RemoveAsync(CodeKey(phone), ct);
            await cache.RemoveAsync(AttemptsKey(phone), ct);
            return true;
        }

        await cache.SetStringAsync(AttemptsKey(phone), (attempts + 1).ToString(),
            new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Ttl }, ct);
        return false;
    }

    private static string CodeKey(string p) => $"otp:code:{p}";
    private static string AttemptsKey(string p) => $"otp:attempts:{p}";
    private static string CooldownKey(string p) => $"otp:cooldown:{p}";
}
