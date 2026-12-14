using Fashire.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fashire.Modules.Identity.Persistence;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasIndex(x => x.PhoneNumber).IsUnique();
        b.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        b.HasOne(x => x.DesignerProfile).WithOne(x => x.User).HasForeignKey<DesignerProfile>(x => x.UserId);
    }
}

internal sealed class DesignerProfileConfiguration : IEntityTypeConfiguration<DesignerProfile>
{
    public void Configure(EntityTypeBuilder<DesignerProfile> b)
    {
        b.ToTable("designer_profiles");
        b.HasKey(x => x.UserId);
        b.Property(x => x.Specialization).HasMaxLength(150);
        b.Property(x => x.City).HasMaxLength(100);
        b.Property(x => x.Bio).HasMaxLength(2000);
        b.Property(x => x.ProposalsPeriod).HasMaxLength(7);
        b.Property(x => x.AvailableBalance).HasPrecision(18, 2);
        b.Property(x => x.Rating).HasPrecision(3, 2);
        b.HasIndex(x => new { x.IsPromoted, x.IsPro });
    }
}
