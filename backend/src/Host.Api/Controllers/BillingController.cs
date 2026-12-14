using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Billing.Merchant;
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

    /// <summary>Designer boost at the top of the catalog: 25 000 so'm / 7 days or 50 000 / 14 days (durationDays).</summary>
    [HttpPost("designer-boost"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Boost(PayRequest req, CancellationToken ct) =>
        (await billing.BoostDesignerAsync(me.Id, req.Provider, req.DurationDays, ct)).ToActionResult();

    /// <summary>Sandbox payout of the available balance.</summary>
    [HttpPost("withdraw"), Authorize(Roles = Roles.Designer)]
    public async Task<ActionResult> Withdraw(WithdrawRequest req, CancellationToken ct) => (await billing.WithdrawAsync(me.Id, req, ct)).ToActionResult();

    [HttpGet("transactions")]
    public Task<List<TransactionDto>> Transactions(CancellationToken ct) => billing.GetMyTransactionsAsync(me.Id, ct);
}

/// <summary>
/// Payme Merchant API endpoint (configure this URL in the Payme merchant cabinet). JSON-RPC 2.0, Basic auth "Paycom:{key}",
/// caller IP checked against Payments:Payme:AllowedIps. Always answers HTTP 200 with a JSON-RPC result or error, as Payme requires.
/// </summary>
[ApiController]
[Route("api/billing/payme")]
[AllowAnonymous]
[Tags("6. Billing – provider callbacks")]
public sealed class PaymeController(PaymeMerchantService payme, IOptions<PaymentOptions> options, ILogger<PaymeController> logger) : ControllerBase
{
    [HttpPost]
    [Consumes("application/json")]
    public async Task<ActionResult> Rpc(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var raw = await reader.ReadToEndAsync(ct);
        if (!IpAllowList.IsAllowed(HttpContext.Connection.RemoteIpAddress, options.Value.Payme.AllowedIps))
        {
            logger.LogWarning("Payme callback from disallowed IP {Ip}", HttpContext.Connection.RemoteIpAddress);
            // Handling without credentials yields the standard JSON-RPC auth error (-32504).
            var denied = await payme.HandleAsync(raw, authorizationHeader: null, ct);
            return Content(denied.ToJsonString(), "application/json");
        }
        var response = await payme.HandleAsync(raw, Request.Headers.Authorization.ToString(), ct);
        return Content(response.ToJsonString(), "application/json");
    }
}

/// <summary>
/// Click SHOP-API endpoints (configure Prepare / Complete URLs in the Click merchant cabinet).
/// Form-encoded requests, MD5 sign_string verification, caller IP checked against Payments:Click:AllowedIps.
/// </summary>
[ApiController]
[Route("api/billing/click")]
[AllowAnonymous]
[Tags("6. Billing – provider callbacks")]
public sealed class ClickController(ClickMerchantService click, IOptions<PaymentOptions> options, ILogger<ClickController> logger) : ControllerBase
{
    [HttpPost("prepare"), Consumes("application/x-www-form-urlencoded")]
    public Task<ActionResult> Prepare(CancellationToken ct) => HandleAsync(click.PrepareAsync, ct);

    [HttpPost("complete"), Consumes("application/x-www-form-urlencoded")]
    public Task<ActionResult> Complete(CancellationToken ct) => HandleAsync(click.CompleteAsync, ct);

    private async Task<ActionResult> HandleAsync(Func<ClickRequest, CancellationToken, Task<Dictionary<string, object?>>> handler, CancellationToken ct)
    {
        var form = (await Request.ReadFormAsync(ct)).ToDictionary(k => k.Key, v => v.Value.ToString());
        ClickRequest req;
        try { req = ClickRequest.FromForm(form); }
        catch (Exception ex) when (ex is KeyNotFoundException or FormatException or OverflowException)
        {
            return Ok(new Dictionary<string, object?> { ["error"] = ClickMerchantService.BadRequest, ["error_note"] = "Error in request from click" });
        }

        if (!IpAllowList.IsAllowed(HttpContext.Connection.RemoteIpAddress, options.Value.Click.AllowedIps))
        {
            logger.LogWarning("Click callback from disallowed IP {Ip}", HttpContext.Connection.RemoteIpAddress);
            return Ok(new Dictionary<string, object?>
            {
                ["click_trans_id"] = req.ClickTransId, ["merchant_trans_id"] = req.MerchantTransId,
                ["error"] = ClickMerchantService.SignFailed, ["error_note"] = "SIGN CHECK FAILED!",
            });
        }
        return Ok(await handler(req, ct));
    }
}
