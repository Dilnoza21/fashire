using System.Text.Json;
using Fashire.Modules.AiAssistant;
using Fashire.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fashire.Modules.Portfolio.Domain;

public enum AiTaggingStatus { Pending, Done, Failed }

public class PortfolioItem : BaseEntity
{
    public Guid DesignerId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string? ImageKey { get; set; }
    public List<string> AiTags { get; set; } = [];
    public string? AiSource { get; set; }
    /// <summary>Vision AI runs as a Hangfire background job after upload (TZ 4.3).</summary>
    public AiTaggingStatus AiStatus { get; set; } = AiTaggingStatus.Done;
    /// <summary>True when the work was completed and paid through platform escrow ("Tasdiqlangan amaliy ish").</summary>
    public bool IsVerifiedWork { get; set; }
    public Guid? SourceContractId { get; set; }
    /// <summary>64-bit perceptual hash (dHash) of the image, for originality checks of deliverables.</summary>
    public long? PerceptualHash { get; set; }
    /// <summary>Vision AI style profile (<see cref="StyleProfile"/>) as jsonb.</summary>
    public string? StyleProfileJson { get; set; }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public StyleProfile? GetStyle() => StyleProfileJson is null ? null : JsonSerializer.Deserialize<StyleProfile>(StyleProfileJson, Json);
    public void SetStyle(StyleProfile? style) => StyleProfileJson = style is null ? null : JsonSerializer.Serialize(style, Json);
}

internal sealed class PortfolioItemConfiguration : IEntityTypeConfiguration<PortfolioItem>
{
    public void Configure(EntityTypeBuilder<PortfolioItem> b)
    {
        b.ToTable("portfolio_items");
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.Description).HasMaxLength(2000);
        b.Property(x => x.ImageUrl).HasMaxLength(1000);
        b.Property(x => x.ImageKey).HasMaxLength(500);
        b.Property(x => x.AiSource).HasMaxLength(100);
        b.Property(x => x.AiTags).HasColumnType("jsonb");
        b.Property(x => x.StyleProfileJson).HasColumnType("jsonb");
        b.Property(x => x.AiStatus).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(x => x.DesignerId);
        b.HasIndex(x => x.SourceContractId).IsUnique().HasFilter("\"SourceContractId\" IS NOT NULL");
    }
}
