using Fashire.Shared.Domain;
using Fashire.Shared.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fashire.Modules.Jobs.Domain;

public enum OrderStatus { Open, InProgress, Completed, Cancelled }
public enum ProposalStatus { Pending, Accepted, Rejected }

public class Order : BaseEntity
{
    public Guid ClientId { get; set; }
    public string Title { get; set; } = "";
    public string RawDescription { get; set; } = "";
    /// <summary>AI-generated structured TZ (jsonb).</summary>
    public string? StructuredTzJson { get; set; }
    public List<string> Tags { get; set; } = [];
    public decimal BudgetAmount { get; set; }
    public int DeadlineDays { get; set; }
    public bool IsUrgentTop { get; set; }
    public DateTime? UrgentUntil { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Open;

    public List<Proposal> Proposals { get; set; } = [];

    public bool IsUrgentActive(DateTime now) => IsUrgentTop && (UrgentUntil is null || UrgentUntil > now);

    public void MakeUrgentTop(DateTime now, int days = Prices.BoostDurationDays)
    {
        var from = IsUrgentActive(now) && UrgentUntil > now ? UrgentUntil!.Value : now;
        IsUrgentTop = true;
        UrgentUntil = from.AddDays(days);
    }
}

public class Proposal : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = default!;
    public Guid DesignerId { get; set; }
    public decimal ProposedPrice { get; set; }
    public int ProposedDays { get; set; }
    public string CoverLetter { get; set; } = "";
    /// <summary>Snapshot of the designer's PRO status at submit time – PRO proposals are listed first.</summary>
    public bool IsProPriority { get; set; }
    public ProposalStatus Status { get; set; } = ProposalStatus.Pending;
}

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders");
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.RawDescription).HasMaxLength(5000);
        b.Property(x => x.StructuredTzJson).HasColumnType("jsonb");
        b.Property(x => x.Tags).HasColumnType("jsonb");
        b.Property(x => x.BudgetAmount).HasPrecision(18, 2);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(x => new { x.Status, x.IsUrgentTop, x.CreatedAt });
        b.HasIndex(x => x.ClientId);
        b.HasMany(x => x.Proposals).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
    }
}

internal sealed class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> b)
    {
        b.ToTable("proposals");
        b.Property(x => x.ProposedPrice).HasPrecision(18, 2);
        b.Property(x => x.CoverLetter).HasMaxLength(3000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(x => new { x.OrderId, x.DesignerId }).IsUnique();
        b.HasIndex(x => x.DesignerId);
    }
}
