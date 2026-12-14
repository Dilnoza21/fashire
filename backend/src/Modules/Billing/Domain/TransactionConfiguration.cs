using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fashire.Modules.Billing.Domain;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> b)
    {
        b.ToTable("transactions");
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Provider).HasMaxLength(30);
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.ExternalId).HasMaxLength(100);
        b.Property(x => x.CheckoutUrl).HasMaxLength(1000);
        b.HasIndex(x => x.UserId);
        b.HasIndex(x => new { x.Provider, x.ProviderCreateTime });
        b.HasIndex(x => x.ContractId);
        b.HasIndex(x => new { x.Provider, x.ExternalId }).IsUnique().HasFilter("\"ExternalId\" IS NOT NULL");
    }
}
