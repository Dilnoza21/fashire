using System.Security.Cryptography;
using System.Text;
using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Billing.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/billing")]
[Authorize]
[Tags("6. Billing")]
public sealed class BillingController(BillingService billing, ICurrentUser me) : ControllerBase
{
    [HttpGet("pricing"), AllowAnonymous]
    public PricingDto Pricing() => billing.GetPricing();

    /// <summary>PRO account: 49 000 so'm / 30 days → 5% commission, unlimited proposals, priority placement.</summary>
    [HttpPost("pro"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Pro(PayRequest req, CancellationToken ct) => (await billing.SubscribeProAsync(me.Id, req.Provider, ct)).ToActionResult();

    /// <summary>Designer boost: 25 000 so'm / 7 days at the top of the catalog.</summary>
    [HttpPost("designer-boost"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Boost(PayRequest req, CancellationToken ct) => (await billing.BoostDesignerAsync(me.Id, req.Provider, ct)).ToActionResult();

    /// <summary>Sandbox payout of the available balance.</summary>
    [HttpPost("withdraw"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Withdraw(WithdrawRequest req, CancellationToken ct) => (await billing.WithdrawAsync(me.Id, req, ct)).ToActionResult();

    [HttpGet("transactions")]
    public Task<List<TransactionDto>> Transactions(CancellationToken ct) => billing.GetMyTransactionsAsync(me.Id, ct);
}

/// <summary>
/// Payment provider callbacks (used when real Payme/Click keys are configured).
/// Body: {"transactionId": "...", "externalId": "...", "status": "success|failed"};
/// header X-Signature = hex(HMAC-SHA256(rawBody, Payments:WebhookSecret)). Processing is idempotent.
/// </summary>
[ApiController]
[Route("api/billing/webhooks")]
[AllowAnonymous]
[Tags("6. Billing")]
public sealed class PaymentWebhooksController(BillingService billing, IOptions<PaymentOptions> options) : ControllerBase
{
    public sealed record WebhookPayload(Guid TransactionId, string ExternalId, string Status);

    [HttpPost("{provider}")]
    public async Task<ActionResult> Receive(string provider, CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var raw = await reader.ReadToEndAsync(ct);
        var expected = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Value.WebhookSecret), Encoding.UTF8.GetBytes(raw)));
        var given = Request.Headers["X-Signature"].ToString().ToLowerInvariant();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(given)))
            return Unauthorized(new { error = "invalid_signature" });

        var payload = System.Text.Json.JsonSerializer.Deserialize<WebhookPayload>(raw, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        if (payload is null) return BadRequest();
        var success = payload.Status.Equals("success", StringComparison.OrdinalIgnoreCase);
        return (await billing.ConfirmFromWebhookAsync(payload.TransactionId, payload.ExternalId, success, ct)).ToActionResult();
    }
}
