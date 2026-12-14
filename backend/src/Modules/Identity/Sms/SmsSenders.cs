using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.Identity.Sms;

public sealed class SmsOptions
{
    public const string Section = "Sms";
    public string? EskizEmail { get; set; }
    public string? EskizPassword { get; set; }
    public string EskizFrom { get; set; } = "4546";
    public string EskizBaseUrl { get; set; } = "https://notify.eskiz.uz/api/";
    /// <summary>Fixed OTP used by the sandbox sender.</summary>
    public string SandboxCode { get; set; } = "12345";
    public bool IsSandbox => string.IsNullOrWhiteSpace(EskizEmail) || string.IsNullOrWhiteSpace(EskizPassword);
}

/// <summary>Adapter for SMS providers (Eskiz.uz in production, a logging mock in development).</summary>
public interface ISmsSender
{
    bool IsSandbox { get; }
    Task SendAsync(string phone, string message, CancellationToken ct = default);
}

public sealed class SandboxSmsSender(ILogger<SandboxSmsSender> logger) : ISmsSender
{
    public bool IsSandbox => true;
    public Task SendAsync(string phone, string message, CancellationToken ct = default)
    {
        logger.LogInformation("[SMS sandbox] {Phone}: {Message}", phone, message);
        return Task.CompletedTask;
    }
}

/// <summary>Eskiz.uz adapter: logs in with email/password, caches the bearer token and sends SMS.</summary>
public sealed class EskizSmsSender(HttpClient http, IOptions<SmsOptions> options, ILogger<EskizSmsSender> logger) : ISmsSender
{
    private readonly SmsOptions _o = options.Value;
    private static string? _token;
    private static DateTime _tokenExpires;
    private static readonly SemaphoreSlim Lock = new(1, 1);

    public bool IsSandbox => false;

    public async Task SendAsync(string phone, string message, CancellationToken ct = default)
    {
        var token = await GetTokenAsync(ct);
        using var req = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(_o.EskizBaseUrl), "message/sms/send"));
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["mobile_phone"] = phone.TrimStart('+'),
            ["message"] = message,
            ["from"] = _o.EskizFrom,
        });
        var res = await http.SendAsync(req, ct);
        if (!res.IsSuccessStatusCode)
        {
            logger.LogError("Eskiz SMS failed: {Status} {Body}", res.StatusCode, await res.Content.ReadAsStringAsync(ct));
            throw new InvalidOperationException("SMS yuborib bo'lmadi");
        }
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (_token is not null && _tokenExpires > DateTime.UtcNow) return _token;
        await Lock.WaitAsync(ct);
        try
        {
            if (_token is not null && _tokenExpires > DateTime.UtcNow) return _token;
            var res = await http.PostAsync(new Uri(new Uri(_o.EskizBaseUrl), "auth/login"), new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["email"] = _o.EskizEmail!,
                ["password"] = _o.EskizPassword!,
            }), ct);
            res.EnsureSuccessStatusCode();
            var json = await res.Content.ReadFromJsonAsync<JsonElement>(ct);
            _token = json.GetProperty("data").GetProperty("token").GetString();
            _tokenExpires = DateTime.UtcNow.AddDays(25);
            return _token!;
        }
        finally { Lock.Release(); }
    }
}
