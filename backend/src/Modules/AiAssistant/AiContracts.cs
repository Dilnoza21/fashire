namespace Fashire.Modules.AiAssistant;

public sealed record StructuredTz(
    string Title,
    string Category,
    string Summary,
    IReadOnlyList<string> Deliverables,
    IReadOnlyList<string> RequiredFiles,
    IReadOnlyList<string> Skills,
    decimal? SuggestedBudgetUzs,
    int? SuggestedDeadlineDays,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> OpenQuestions,
    string Source,
    TechPackDraft? TechPack = null);

/// <summary>Fabric line of a tech pack draft. Purpose: "asosiy mato" | "astar" | "dublerin" | "qo'shimcha mato".</summary>
public sealed record FabricSpec(string Name, string? Composition, string Purpose);

/// <summary>
/// Fashion-specific tech pack draft built from the client's text (and optional reference image).
/// Unknown values are null and listed in MissingInfo; nothing is invented.
/// </summary>
public sealed record TechPackDraft(
    string? GarmentType,
    string? TargetGroup,
    string? Silhouette,
    IReadOnlyList<FabricSpec> Fabrics,
    string? SizeRange,
    int? Quantity,
    IReadOnlyList<string> ConstructionDetails,
    IReadOnlyList<string> RequiredWork,
    string Complexity,
    string ComplexityReason,
    decimal? EstimatedPriceUzsMin,
    decimal? EstimatedPriceUzsMax,
    string PriceReasoning,
    IReadOnlyList<string> MissingInfo);

public sealed record ImageTagResult(IReadOnlyList<string> Tags, string Description, string Source, StyleProfile? Style = null);

/// <summary>
/// Style profile of one portfolio work (Vision AI). WorkType: eskiz | lekala | 3d | tech-pack | tayyor-mahsulot.
/// StyleKeywords: 3–6 (e.g. "minimalizm", "milliy naqsh"); Techniques: e.g. "drapirovka", "kashtachilik".
/// </summary>
public sealed record StyleProfile(string WorkType, string? GarmentType, string? Silhouette, IReadOnlyList<string> StyleKeywords,
    IReadOnlyList<string> Techniques);

/// <summary>
/// A designer pre-selected by the deterministic matcher, with the facts the AI may cite in its reason.
/// BestWorks: short descriptions of the 3 most relevant works ("title — tags — tasdiqlangan").
/// </summary>
public sealed record DesignerCandidate(
    Guid DesignerId, string FullName, string Specialization, bool IsPro, double PrefilterScore, int PrefilterMatchScore,
    IReadOnlyList<string> MatchedSkills, IReadOnlyList<string> StyleKeywords, IReadOnlyList<string> GarmentTypes,
    IReadOnlyList<string> Techniques, int RelevantWorks, int VerifiedRelevantWorks, int GarmentWorks, int CompletedOrders,
    decimal Rating, int RatingCount, IReadOnlyList<string> BestWorks);

/// <summary>AI (or fallback) verdict for one designer: 0–100 match score and an Uzbek reason.</summary>
public sealed record DesignerRanking(Guid DesignerId, int MatchScore, string Reason, string Source);

/// <summary>Adapter for AI providers. Implementations must never throw for "AI unavailable": fall back instead.</summary>
public interface IAiAssistant
{
    /// <param name="image">Optional reference image (sketch or sample photo); the AI reads silhouette, details and garment type from it.</param>
    Task<StructuredTz> GenerateTzAsync(string rawText, byte[]? image = null, string? contentType = null, CancellationToken ct = default);
    Task<ImageTagResult> TagImageAsync(byte[] image, string contentType, string? title, string? description, CancellationToken ct = default);

    /// <summary>Re-ranks pre-selected candidates for an order and returns the best 3 with a score and a reason.</summary>
    Task<IReadOnlyList<DesignerRanking>> RankDesignersAsync(StructuredTz tz, IReadOnlyList<DesignerCandidate> candidates, CancellationToken ct = default);
}

public sealed class AiOptions
{
    public const string Section = "Ai";
    public string? AnthropicApiKey { get; set; }
    public string Model { get; set; } = "claude-opus-5-5";
    /// <summary>low | medium | high. Tagging and TZ drafting are simple tasks, so low keeps cost and latency down.</summary>
    public string Effort { get; set; } = "low";
    public bool Enabled => !string.IsNullOrWhiteSpace(AnthropicApiKey);
}

public static class FashionTags
{
    /// <summary>Controlled vocabulary used by both the AI and the fallback, so tags stay filterable.</summary>
    public static readonly string[] All =
    [
        "#eskiz", "#lekala", "#3d", "#techpack", "#konstruktor", "#tayyor-mahsulot", "#tikuv",
        "#ayollar", "#erkaklar", "#bolalar", "#milliy", "#ko'ylak", "#kostyum", "#ustki-kiyim",
        "#sport", "#korporativ", "#kelinlik", "#trikotaj", "#aksessuar", "#print", "#moodboard",
    ];
}
