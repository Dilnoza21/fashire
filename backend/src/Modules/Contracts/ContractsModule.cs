using Fashire.Modules.Contracts.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Fashire.Modules.Contracts;

public static class ContractsModule
{
    public static IServiceCollection AddContractsModule(this IServiceCollection services)
    {
        services.AddSingleton<WatermarkService>();
        services.AddScoped<ContractService>();
        services.AddScoped<OriginalityChecker>();
        return services;
    }
}
