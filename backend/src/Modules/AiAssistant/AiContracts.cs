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
    string Source);

public sealed record ImageTagResult(IReadOnlyList<string> Tags, string Description, string Source);

/// <summary>Adapter for AI providers. Implementations must never throw for "AI unavailable": fall back instead.</summary>
public interface IAiAssistant
{
    Task<StructuredTz> GenerateTzAsync(string rawText, CancellationToken ct = default);
    Task<ImageTagResult> TagImageAsync(byte[] image, string contentType, string? title, string? description, CancellationToken ct = default);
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
