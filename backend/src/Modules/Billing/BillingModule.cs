using Fashire.Modules.Billing.Commission;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Billing.Merchant;
using Fashire.Modules.Billing.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fashire.Modules.Billing;

public static class BillingModule
{
    public static IServiceCollection AddBillingModule(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<PaymentOptions>(config.GetSection(PaymentOptions.Section));
        var o = config.GetSection(PaymentOptions.Section).Get<PaymentOptions>() ?? new PaymentOptions();

        // Adapter selection: real checkout when merchant keys are configured, otherwise 1-click sandbox.
        if (o.Payme.IsConfigured) services.AddSingleton<IPaymentGateway>(new PaymeCheckoutAdapter(o.Payme, o.ReturnUrl));
        else services.AddSingleton<IPaymentGateway, PaymeSandboxAdapter>();
        if (o.Click.IsConfigured) services.AddSingleton<IPaymentGateway>(new ClickCheckoutAdapter(o.Click, o.ReturnUrl));
        else services.AddSingleton<IPaymentGateway, ClickSandboxAdapter>();
        services.AddSingleton<PaymentGatewayResolver>();

        services.AddSingleton<ICommissionStrategy, ProCommission>();
        services.AddSingleton<ICommissionStrategy, StandardCommission>();
        services.AddSingleton<CommissionCalculator>();

        services.AddScoped<BillingService>();
        services.AddScoped<PaymeMerchantService>();
        services.AddScoped<ClickMerchantService>();
        return services;
    }
}
