using Fashire.Modules.Identity.Services;
using Fashire.Modules.Identity.Sms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.Identity;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<SmsOptions>(config.GetSection(SmsOptions.Section));
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));
        services.Configure<AuthOptions>(config.GetSection(AuthOptions.Section));

        var sms = config.GetSection(SmsOptions.Section).Get<SmsOptions>() ?? new SmsOptions();
        if (sms.IsSandbox) services.AddSingleton<ISmsSender, SandboxSmsSender>();
        else services.AddHttpClient<ISmsSender, EskizSmsSender>();

        services.AddSingleton<ISmsSenderInfo>(sp =>
            new SmsSenderInfo(sms.IsSandbox, sp.GetRequiredService<IOptions<SmsOptions>>().Value.SandboxCode));
        services.AddScoped<OtpService>();
        services.AddSingleton<JwtTokenService>();
        services.AddScoped<RefreshTokenStore>();
        services.AddScoped<AuthService>();
        return services;
    }

    private sealed record SmsSenderInfo(bool IsSandbox, string SandboxCode) : ISmsSenderInfo;
}
