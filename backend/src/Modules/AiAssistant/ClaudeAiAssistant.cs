using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fashire.Modules.AiAssistant;

/// <summary>
/// Claude adapter (Anthropic C# SDK). Uses structured outputs (JSON schema) so the reply is always parseable,
/// and falls back to <see cref="KeywordAiAssistant"/> on refusal, timeout or any API error.
/// </summary>
public sealed class ClaudeAiAssistant(IOptions<AiOptions> options, KeywordAiAssistant fallback, ILogger<ClaudeAiAssistant> logger) : IAiAssistant
{
    private readonly AiOptions _o = options.Value;
    private readonly AnthropicClient _client = new() { ApiKey = options.Value.AnthropicApiKey };
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private const string TzSystem =
        "Siz O'zbekistondagi moda dizaynerlari frilans platformasining yordamchisisiz. Buyurtmachi oddiy tilda (o'zbek yoki rus) " +
        "nima kerakligini yozadi. Siz undan dizayner uchun aniq texnik topshiriq (TZ) tuzasiz. Barcha matnlarni o'zbek tilida (lotin) yozing. " +
        "Matnda yo'q narsani o'ylab topmang: noma'lum byudjet yoki muddat uchun null qaytaring va savolni openQuestions ga qo'shing. " +
        "Byudjet so'mda. Teglarni faqat ushbu ro'yxatdan tanlang: ";

    private const string TagSystem =
        "Siz moda dizayni portfoliosidagi rasmlarni tahlil qilasiz (eskiz, lekala, 3D render, tech pack, tayyor mahsulot). " +
        "Rasmda ko'rinadigan narsaga asoslanib 2-6 ta teg tanlang va o'zbek tilida (lotin) 1-2 gaplik tavsif yozing. Teglar faqat ushbu ro'yxatdan: ";

    public async Task<StructuredTz> GenerateTzAsync(string rawText, CancellationToken ct = default)
    {
        try
        {
            var response = await _client.Messages.Create(new MessageCreateParams
            {
                Model = _o.Model,
                MaxTokens = 4000,
                System = TzSystem + string.Join(", ", FashionTags.All),
                OutputConfig = new OutputConfig { Effort = ParseEffort(), Format = new JsonOutputFormat { Schema = TzSchema } },
                Messages = [new UserMessageParam { Content = rawText }],
            }, ct);

            var json = ReadJson(response);
            if (json is null) return await fallback.GenerateTzAsync(rawText, ct);
            var dto = JsonSerializer.Deserialize<TzDto>(json, Json)!;
            return new StructuredTz(dto.Title, dto.Category, dto.Summary, dto.Deliverables, dto.RequiredFiles, dto.Skills,
                dto.SuggestedBudgetUzs, dto.SuggestedDeadlineDays, Normalize(dto.Tags), dto.OpenQuestions, $"claude:{_o.Model}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Claude TZ generation failed, using keyword fallback");
            return await fallback.GenerateTzAsync(rawText, ct);
        }
    }

    public async Task<ImageTagResult> TagImageAsync(byte[] image, string contentType, string? title, string? description, CancellationToken ct = default)
    {
        var mediaType = contentType switch
        {
            "image/png" => MediaType.ImagePng,
            "image/gif" => MediaType.ImageGif,
            "image/webp" => MediaType.ImageWebP,
            "image/jpeg" or "image/jpg" => MediaType.ImageJpeg,
            _ => (MediaType?)null,
        };
        if (mediaType is null) return await fallback.TagImageAsync(image, contentType, title, description, ct);

        try
        {
            var response = await _client.Messages.Create(new MessageCreateParams
            {
                Model = _o.Model,
                MaxTokens = 2000,
                System = TagSystem + string.Join(", ", FashionTags.All),
                OutputConfig = new OutputConfig { Effort = ParseEffort(), Format = new JsonOutputFormat { Schema = TagSchema } },
                Messages =
                [
                    new UserMessageParam
                    {
                        Content = new List<ContentBlockParam>
                        {
                            new ImageBlockParam { Source = new Base64ImageSource { Data = Convert.ToBase64String(image), MediaType = mediaType.Value } },
                            new TextBlockParam { Text = $"Sarlavha: {title}\nDizayner izohi: {description}" },
                        },
                    },
                ],
            }, ct);

            var json = ReadJson(response);
            if (json is null) return await fallback.TagImageAsync(image, contentType, title, description, ct);
            var dto = JsonSerializer.Deserialize<TagDto>(json, Json)!;
            return new ImageTagResult(Normalize(dto.Tags), dto.Description, $"claude:{_o.Model}");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Claude image tagging failed, using keyword fallback");
            return await fallback.TagImageAsync(image, contentType, title, description, ct);
        }
    }

    private string? ReadJson(Message response)
    {
        if (response.StopReason == "refusal")
        {
            logger.LogWarning("Claude declined the request ({Category})", response.StopDetails?.Category);
            return null;
        }
        return response.Content.Select(b => b.Value).OfType<TextBlock>().FirstOrDefault()?.Text;
    }

    private Effort ParseEffort() => _o.Effort.ToLowerInvariant() switch
    {
        "medium" => Effort.Medium,
        "high" => Effort.High,
        _ => Effort.Low,
    };

    private static List<string> Normalize(IEnumerable<string> tags) =>
        tags.Select(t => t.StartsWith('#') ? t.ToLowerInvariant() : "#" + t.ToLowerInvariant())
            .Where(t => FashionTags.All.Contains(t)).Distinct().ToList();

    private static Dictionary<string, JsonElement> Schema(object properties, string[] required) => new()
    {
        ["type"] = JsonSerializer.SerializeToElement("object"),
        ["properties"] = JsonSerializer.SerializeToElement(properties),
        ["required"] = JsonSerializer.SerializeToElement(required),
        ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
    };

    private static readonly object StrArr = new { type = "array", items = new { type = "string" } };

    private static readonly Dictionary<string, JsonElement> TzSchema = Schema(new Dictionary<string, object>
    {
        ["title"] = new { type = "string" },
        ["category"] = new { type = "string" },
        ["summary"] = new { type = "string" },
        ["deliverables"] = StrArr,
        ["requiredFiles"] = StrArr,
        ["skills"] = StrArr,
        ["suggestedBudgetUzs"] = new { type = new[] { "number", "null" } },
        ["suggestedDeadlineDays"] = new { type = new[] { "integer", "null" } },
        ["tags"] = StrArr,
        ["openQuestions"] = StrArr,
    }, ["title", "category", "summary", "deliverables", "requiredFiles", "skills", "suggestedBudgetUzs", "suggestedDeadlineDays", "tags", "openQuestions"]);

    private static readonly Dictionary<string, JsonElement> TagSchema = Schema(new Dictionary<string, object>
    {
        ["tags"] = StrArr,
        ["description"] = new { type = "string" },
    }, ["tags", "description"]);

    private sealed record TzDto(string Title, string Category, string Summary, List<string> Deliverables, List<string> RequiredFiles,
        List<string> Skills, decimal? SuggestedBudgetUzs, int? SuggestedDeadlineDays, List<string> Tags, List<string> OpenQuestions);

    private sealed record TagDto(List<string> Tags, string Description);
}
