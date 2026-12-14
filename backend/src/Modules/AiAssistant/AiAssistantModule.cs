using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fashire.Modules.AiAssistant;

public static class AiAssistantModule
{
    public static IServiceCollection AddAiAssistantModule(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<AiOptions>(config.GetSection(AiOptions.Section));
        services.AddSingleton<KeywordAiAssistant>();
        var ai = config.GetSection(AiOptions.Section).Get<AiOptions>() ?? new AiOptions();
        if (ai.Enabled) services.AddSingleton<IAiAssistant, ClaudeAiAssistant>();
        else services.AddSingleton<IAiAssistant>(sp => sp.GetRequiredService<KeywordAiAssistant>());
        return services;
    }
}
