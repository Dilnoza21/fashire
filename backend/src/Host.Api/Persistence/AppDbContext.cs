using Fashire.Modules.Billing.Domain;
using Fashire.Modules.Chat.Domain;
using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Modules.Portfolio.Domain;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Host.Api.Persistence;

/// <summary>
/// Single PostgreSQL unit of work for the modular monolith. Each module owns its entities and
/// IEntityTypeConfiguration classes; modules depend only on the base DbContext (db.Set&lt;T&gt;()).
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<DesignerProfile> DesignerProfiles => Set<DesignerProfile>();
    public DbSet<PortfolioItem> PortfolioItems => Set<PortfolioItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    public static readonly System.Reflection.Assembly[] ModuleAssemblies =
    [
        typeof(User).Assembly, typeof(PortfolioItem).Assembly, typeof(Order).Assembly, typeof(Contract).Assembly,
        typeof(ChatMessage).Assembly, typeof(Transaction).Assembly,
    ];

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var assembly in ModuleAssemblies.Distinct())
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);
    }
}
