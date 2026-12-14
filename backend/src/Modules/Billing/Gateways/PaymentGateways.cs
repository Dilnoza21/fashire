using System.Text;
using Fashire.Modules.Billing.Domain;
using Fashire.Shared.Payments;

namespace Fashire.Modules.Billing.Gateways;

public sealed class PaymentOptions
{
    public const string Section = "Payments";
    public PaymeOptions Payme { get; set; } = new();
    public ClickOptions Click { get; set; } = new();
    public string ReturnUrl { get; set; } = "http://localhost:3000/client";
}

public sealed class PaymeOptions
{
    public string? MerchantId { get; set; }
    /// <summary>Merchant key from the Payme cabinet (test key in the sandbox). Used for Basic auth "Paycom:{key}".</summary>
    public string? SecretKey { get; set; }
    /// <summary>Allowed callback source IPs (Payme publishes its range). Empty = allow any (development only).</summary>
    public string[] AllowedIps { get; set; } = [];
    public string CheckoutUrl { get; set; } = "https://checkout.paycom.uz";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(MerchantId) && !string.IsNullOrWhiteSpace(SecretKey);
}

public sealed class ClickOptions
{
    public string? ServiceId { get; set; }
    public string? MerchantId { get; set; }
    public string? SecretKey { get; set; }
    /// <summary>Allowed callback source IPs. Empty = allow any (development only).</summary>
    public string[] AllowedIps { get; set; } = [];
    public string CheckoutUrl { get; set; } = "https://my.click.uz/services/pay";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ServiceId) && !string.IsNullOrWhiteSpace(MerchantId) && !string.IsNullOrWhiteSpace(SecretKey);
}

public sealed record GatewayCheckout(bool CompletedImmediately, string? ExternalId, string? CheckoutUrl);

/// <summary>Adapter over a payment provider. Sandbox adapters confirm instantly; real adapters return a checkout URL and confirm via webhook.</summary>
public interface IPaymentGateway
{
    /// <summary>"payme" or "click".</summary>
    string Key { get; }
    string ProviderName { get; }
    bool IsSandbox { get; }
    Task<GatewayCheckout> CreateCheckoutAsync(Transaction tx, CancellationToken ct = default);
}

public sealed class PaymeSandboxAdapter : IPaymentGateway
{
    public string Key => "payme";
    public string ProviderName => Providers.PaymeSandbox;
    public bool IsSandbox => true;
    public Task<GatewayCheckout> CreateCheckoutAsync(Transaction tx, CancellationToken ct = default) =>
        Task.FromResult(new GatewayCheckout(true, $"payme_sbx_{tx.Id:N}", null));
}

public sealed class ClickSandboxAdapter : IPaymentGateway
{
    public string Key => "click";
    public string ProviderName => Providers.ClickSandbox;
    public bool IsSandbox => true;
    public Task<GatewayCheckout> CreateCheckoutAsync(Transaction tx, CancellationToken ct = default) =>
        Task.FromResult(new GatewayCheckout(true, $"click_sbx_{tx.Id:N}", null));
}

/// <summary>Real Payme checkout link (amount in tiyin). Confirmed by the Payme Merchant API callbacks at /api/billing/payme.</summary>
public sealed class PaymeCheckoutAdapter(PaymeOptions o, string returnUrl) : IPaymentGateway
{
    public string Key => "payme";
    public string ProviderName => Providers.Payme;
    public bool IsSandbox => false;
    public Task<GatewayCheckout> CreateCheckoutAsync(Transaction tx, CancellationToken ct = default)
    {
        var tiyin = (long)(tx.Amount * 100);
        var raw = $"m={o.MerchantId};ac.transaction_id={tx.Id:N};a={tiyin};c={returnUrl}";
        var url = $"{o.CheckoutUrl}/{Convert.ToBase64String(Encoding.UTF8.GetBytes(raw))}";
        return Task.FromResult(new GatewayCheckout(false, null, url));
    }
}

/// <summary>Real Click checkout link. Confirmed by the Click SHOP-API callbacks at /api/billing/click/prepare and /complete.</summary>
public sealed class ClickCheckoutAdapter(ClickOptions o, string returnUrl) : IPaymentGateway
{
    public string Key => "click";
    public string ProviderName => Providers.Click;
    public bool IsSandbox => false;
    public Task<GatewayCheckout> CreateCheckoutAsync(Transaction tx, CancellationToken ct = default)
    {
        var url = $"{o.CheckoutUrl}?service_id={o.ServiceId}&merchant_id={o.MerchantId}&amount={tx.Amount:0.00}" +
                  $"&transaction_param={tx.Id:N}&return_url={Uri.EscapeDataString(returnUrl)}";
        return Task.FromResult(new GatewayCheckout(false, null, url));
    }
}

public sealed class PaymentGatewayResolver(IEnumerable<IPaymentGateway> gateways)
{
    public IPaymentGateway? Resolve(string? provider)
    {
        var key = (provider ?? "payme").Trim().ToLowerInvariant();
        if (key.StartsWith("payme")) key = "payme";
        else if (key.StartsWith("click")) key = "click";
        return gateways.FirstOrDefault(g => g.Key == key);
    }
}
