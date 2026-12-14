using Fashire.Modules.Contracts.Services;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Host.Api.BackgroundJobs;

/// <summary>Hangfire recurring jobs (registered in Program.cs).</summary>
public sealed class MaintenanceJobs(ContractService contracts, DbContext db, ILogger<MaintenanceJobs> logger)
{
    /// <summary>Hourly: Submitted contracts whose AutoReleaseAt (submit + 5 days) has passed are approved automatically.</summary>
    public async Task AutoReleaseContractsAsync()
    {
        var count = await contracts.AutoReleaseDueAsync(CancellationToken.None);
        if (count > 0) logger.LogInformation("Auto-release job approved {Count} contract(s)", count);
    }

    /// <summary>Hourly: switch off expired PRO, designer boost and Top-order flags.</summary>
    public async Task ExpirePaidFeaturesAsync()
    {
        var now = DateTime.UtcNow;
        var profiles = await db.Set<DesignerProfile>()
            .Where(p => (p.IsPro && p.ProExpiresAt <= now) || (p.IsPromoted && p.PromotedUntil <= now)).ToListAsync();
        foreach (var p in profiles) p.ExpireFlags(now);

        var orders = await db.Set<Order>().Where(o => o.IsUrgentTop && o.UrgentUntil <= now).ToListAsync();
        foreach (var o in orders) o.IsUrgentTop = false;

        await db.SaveChangesAsync();
        if (profiles.Count + orders.Count > 0)
            logger.LogInformation("Expired {Profiles} designer flag(s) and {Orders} top order(s)", profiles.Count, orders.Count);
    }
}
