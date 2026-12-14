using Fashire.Modules.Portfolio.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Fashire.Modules.Portfolio;

public static class PortfolioModule
{
    public static IServiceCollection AddPortfolioModule(this IServiceCollection services)
    {
        services.AddScoped<PortfolioService>();
        services.AddScoped<DesignerCatalogService>();
        return services;
    }
}
