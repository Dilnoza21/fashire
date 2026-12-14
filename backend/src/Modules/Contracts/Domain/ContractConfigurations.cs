using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fashire.Modules.Contracts.Domain;

internal sealed class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> b)
    {
        b.ToTable("contracts");
        foreach (var p in new[] { nameof(Contract.TotalAmount), nameof(Contract.CommissionAmount), nameof(Contract.DesignerNetAmount) })
            b.Property(p).HasPrecision(18, 2);
        b.Property(x => x.CommissionPercent).HasPrecision(5, 2);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.WatermarkedPreviewUrl).HasMaxLength(1000);
        b.Property(x => x.PreviewStatus).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.OriginalityWarningJson).HasColumnType("jsonb");
        b.Property(x => x.WatermarkedPreviewKey).HasMaxLength(500);
        b.Property(x => x.OriginalDeliverableUrl).HasMaxLength(500);
        b.Property(x => x.DeliverableFileName).HasMaxLength(255);
        b.Property(x => x.DeliverableContentType).HasMaxLength(100);
        b.HasIndex(x => x.OrderId).IsUnique();
        b.HasIndex(x => x.ClientId);
        b.HasIndex(x => x.DesignerId);
        b.HasIndex(x => new { x.Status, x.AutoReleaseAt });
    }
}

internal sealed class DisputeConfiguration : IEntityTypeConfiguration<Dispute>
{
    public void Configure(EntityTypeBuilder<Dispute> b)
    {
        b.ToTable("disputes");
        b.Property(x => x.Reason).HasMaxLength(2000);
        b.Property(x => x.AdminNote).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId);
        b.HasIndex(x => x.Status);
    }
}

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.ToTable("reviews");
        b.Property(x => x.Comment).HasMaxLength(2000);
        b.HasIndex(x => x.ContractId).IsUnique();
        b.HasIndex(x => x.DesignerId);
        b.ToTable(t => t.HasCheckConstraint("CK_reviews_rating", "\"Rating\" BETWEEN 1 AND 5"));
    }
}
