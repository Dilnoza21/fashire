using Fashire.Modules.Jobs.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Fashire.Modules.Jobs;

public static class JobsModule
{
    public static IServiceCollection AddJobsModule(this IServiceCollection services)
    {
        services.AddScoped<OrderService>();
        services.AddScoped<ProposalService>();
        services.AddScoped<Matching.DesignerMatchingService>();
        return services;
    }
}
