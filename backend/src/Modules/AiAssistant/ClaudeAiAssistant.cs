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

    private static readonly string PriceGuide = string.Join(", ",
        FashionVocabulary.BasePriceUzs.Select(kv => $"{kv.Key} ~{KeywordAiAssistant.Som(kv.Value)}"));

    private static readonly string TzSystem =
        "Siz O'zbekistondagi moda dizaynerlari frilans platformasining yordamchisisiz. Buyurtmachi oddiy tilda (o'zbek yoki rus) " +
        "nima kerakligini yozadi. Siz undan dizayner uchun aniq texnik topshiriq (TZ) tuzasiz. Barcha matnlarni o'zbek tilida (lotin) yozing. " +
        "Matnda yo'q narsani o'ylab topmang: noma'lum byudjet yoki muddat uchun null qaytaring va savolni openQuestions ga qo'shing. " +
        "Byudjet so'mda. Bundan tashqari techPack (tech pack qoralamasi) ni to'ldiring: kiyim turi (masalan \"ayollar paltosi\"), " +
        "kim uchun (ayollar / erkaklar / bolalar / uniseks), siluet, matolar (nomi, tarkibi, vazifasi: asosiy mato / astar / dublerin / qo'shimcha mato), o'lchamlar oralig'i, " +
        "partiya hajmi, konstruktiv detallar (yoqa, yeng, cho'ntak, zastyojka, tikuv turlari), kerakli ishlar, murakkablik va narx taxmini. " +
        "QAT'IY QOIDA: matnda yoki rasmda yo'q narsani o'ylab topmang. Noma'lum maydonga null (ro'yxat uchun bo'sh ro'yxat) qaytaring " +
        "va uni missingInfo ga dizayner aniqlashtirishi kerak bo'lgan band sifatida yozing (masalan \"O'lchamlar jadvali berilmagan\", \"Mato tanlanmagan\"). " +
        "Referens rasm berilsa, faqat rasmda aniq ko'rinadigan siluet, detallar va kiyim turini oling. " +
        "Narx taxmini O'zbekiston bozori uchun, so'mda; mo'ljal (bir model uchun): " + PriceGuide + ". Murakkablikka qarab oshiring va " +
        "priceReasoning da 1-2 gapda tushuntiring. Teglarni faqat ushbu ro'yxatdan tanlang: ";


    private static readonly string TagSystem =
        "Siz moda dizayni portfoliosidagi rasmlarni tahlil qilasiz (eskiz, lekala, 3D render, tech pack, tayyor mahsulot). " +
        "Rasmda ko'rinadigan narsaga asoslanib 2-6 ta teg tanlang va o'zbek tilida (lotin) 1-2 gaplik tavsif yozing. " +
        "Shuningdek style (uslub profili) ni to'ldiring: workType (ish turi), garmentType (masalan \"ayollar paltosi\"), silhouette, " +
        "3-6 ta styleKeywords (masalan: " + string.Join(", ", FashionVocabulary.StyleKeywords.Select(k => k.Name)) + ") va " +
        "techniques (masalan: " + string.Join(", ", FashionVocabulary.Techniques.Select(k => k.Name)) + "). " +
        "Faqat rasmda ko'rinadigan yoki dizayner izohida yozilgan narsani yozing; aniqlab bo'lmasa null yoki bo'sh ro'yxat qaytaring. " +
        "Teglar faqat ushbu ro'yxatdan: ";

    private const string RankSystem =
        "Siz moda sanoati bo'yicha rekruitersiz. Buyurtmaning tech pack qoralamasi va oldindan tanlangan dizaynerlar ro'yxati beriladi " +
        "(har birida mos ko'nikmalar, uslub xulosasi, kiyim turlari, texnikalar, tasdiqlangan ishlar soni, reyting va eng mos 3 ta ishi). " +
        "Buyurtmaga eng mos 3 ta dizaynerni tanlang. Avvalo kiyim turi va kerakli ishlar (lekala, gradatsiya, eskiz, 3D...) bo'yicha amaliy tajribaga, " +
        "keyin platformada tasdiqlangan ishlarga, uslub mosligiga va reytingga qarang. Har biriga matchScore (0-100) va o'zbek tilida (lotin) " +
        "1-2 gaplik reason yozing. Reason faqat berilgan faktlarga tayansin (sonlar va ishlar nomi), hech narsani o'ylab topmang. " +
        "Masalan: \"Oxirgi 4 ta ishi ayollar ustki kiyimi, 2 tasi platformada tasdiqlangan lekala — siz so'ragan palto uchun eng yaqin tajriba.\" " +
        "designerId ni aynan berilgan qiymat bilan qaytaring.";

    public async Task<IReadOnlyList<DesignerRanking>> RankDesignersAsync(StructuredTz tz, IReadOnlyList<DesignerCandidate> candidates, CancellationToken ct = default)
    {
        if (candidates.Count == 0) return [];
        var fallbackRanking = await fallback.RankDesignersAsync(tz, candidates, ct);
        try
        {
            var input = JsonSerializer.Serialize(new
            {
                order = new { tz.Title, tz.Summary, tz.Tags, techPack = tz.TechPack },
                candidates = candidates.Select(c => new
                {
                    designerId = c.DesignerId, c.FullName, c.Specialization, c.IsPro, c.MatchedSkills, c.StyleKeywords, c.GarmentTypes,
                    c.Techniques, c.RelevantWorks, c.VerifiedRelevantWorks, c.GarmentWorks, c.CompletedOrders, c.Rating, c.RatingCount,
                    c.BestWorks, prefilterScore = c.PrefilterMatchScore,
                }),
            }, Json);

            var response = await _client.Messages.Create(new MessageCreateParams
            {
                Model = _o.Model,
                MaxTokens = 3000,
                System = RankSystem,
                OutputConfig = new OutputConfig { Effort = ParseEffort(), Format = new JsonOutputFormat { Schema = RankSchema } },
                Messages = [new UserMessageParam { Content = input }],
            }, ct);

            var json = ReadJson(response);
            if (json is null) return fallbackRanking;
            var dto = JsonSerializer.Deserialize<RankDto>(json, Json)!;
            var known = candidates.Select(c => c.DesignerId).ToHashSet();
            var ranked = dto.Matches
                .Where(m => Guid.TryParse(m.DesignerId, out var id) && known.Contains(id))
                .GroupBy(m => Guid.Parse(m.DesignerId)).Select(g => g.First())
                .Take(3)
                .Select(m => new DesignerRanking(Guid.Parse(m.DesignerId), Math.Clamp(m.MatchScore, 0, 100), m.Reason.Trim(), $"claude:{_o.Model}"))
                .ToList();
            // Keep 3 results even if the model returned fewer valid ids.
            ranked.AddRange(fallbackRanking.Where(f => ranked.All(r => r.DesignerId != f.DesignerId)).Take(3 - ranked.Count));
            return ranked;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Claude designer ranking failed, using deterministic ranking");
            return fallbackRanking;
        }
    }

    public async Task<StructuredTz> GenerateTzAsync(string rawText, byte[]? image = null, string? contentType = null, CancellationToken ct = default)
    {
        var mediaType = image is { Length: > 0 } ? ToMediaType(contentType) : null;
        try
        {
            var content = new List<ContentBlockParam>();
            if (mediaType is not null)
                content.Add(new ImageBlockParam { Source = new Base64ImageSource { Data = Convert.ToBase64String(image!), MediaType = mediaType.Value } });
            content.Add(new TextBlockParam { Text = mediaType is null ? rawText : $"Buyurtmachi matni:\n{rawText}\n\n(Yuqoridagi rasm — buyurtmachining referensi.)" });

            var response = await _client.Messages.Create(new MessageCreateParams
            {
                Model = _o.Model,
                MaxTokens = 8000,
                System = TzSystem + string.Join(", ", FashionTags.All),
                OutputConfig = new OutputConfig { Effort = ParseEffort(), Format = new JsonOutputFormat { Schema = TzSchema } },
                Messages = [new UserMessageParam { Content = content }],
            }, ct);

            var json = ReadJson(response);
            if (json is null) return await fallback.GenerateTzAsync(rawText, image, contentType, ct);
            var dto = JsonSerializer.Deserialize<TzDto>(json, Json)!;
            return new StructuredTz(dto.Title, dto.Category, dto.Summary, dto.Deliverables, dto.RequiredFiles, dto.Skills,
                dto.SuggestedBudgetUzs, dto.SuggestedDeadlineDays, Normalize(dto.Tags), dto.OpenQuestions, $"claude:{_o.Model}",
                Sanitize(dto.TechPack));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Claude TZ generation failed, using keyword fallback");
            return await fallback.GenerateTzAsync(rawText, image, contentType, ct);
        }
    }

    public async Task<ImageTagResult> TagImageAsync(byte[] image, string contentType, string? title, string? description, CancellationToken ct = default)
    {
        var mediaType = ToMediaType(contentType);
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
            var style = dto.Style is null ? null : new StyleProfile(
                FashionVocabulary.PortfolioWorkTypes.Contains(dto.Style.WorkType) ? dto.Style.WorkType : "eskiz",
                dto.Style.GarmentType, dto.Style.Silhouette,
                dto.Style.StyleKeywords.Select(k => k.Trim().ToLowerInvariant()).Where(k => k.Length > 0).Distinct().Take(6).ToList(),
                dto.Style.Techniques.Select(k => k.Trim().ToLowerInvariant()).Where(k => k.Length > 0).Distinct().Take(6).ToList());
            return new ImageTagResult(Normalize(dto.Tags), dto.Description, $"claude:{_o.Model}", style);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Claude image tagging failed, using keyword fallback");
            return await fallback.TagImageAsync(image, contentType, title, description, ct);
        }
    }

    private static MediaType? ToMediaType(string? contentType) => contentType?.ToLowerInvariant() switch
    {
        "image/png" => MediaType.ImagePng,
        "image/gif" => MediaType.ImageGif,
        "image/webp" => MediaType.ImageWebP,
        "image/jpeg" or "image/jpg" => MediaType.ImageJpeg,
        _ => null,
    };

    /// <summary>Keeps model output inside the controlled vocabularies (work types, complexity levels, purposes).</summary>
    private static TechPackDraft? Sanitize(TechPackDto? t)
    {
        if (t is null) return null;
        var work = t.RequiredWork.Select(w => w.Trim().ToLowerInvariant()).Where(FashionVocabulary.RequiredWorkTypes.Contains).Distinct().ToList();
        var complexity = FashionVocabulary.ComplexityLevels.FirstOrDefault(c => string.Equals(c, t.Complexity, StringComparison.OrdinalIgnoreCase)) ?? "O'rta";
        var target = t.TargetGroup is null ? null : FashionVocabulary.TargetGroups.FirstOrDefault(g => t.TargetGroup.ToLowerInvariant().Contains(g));
        var fabrics = t.Fabrics.Select(f => new FabricSpec(f.Name, f.Composition,
            FashionVocabulary.FabricPurposes.FirstOrDefault(p => string.Equals(p, f.Purpose, StringComparison.OrdinalIgnoreCase)) ?? "asosiy mato")).ToList();
        decimal? min = t.EstimatedPriceUzsMin is > 0 ? t.EstimatedPriceUzsMin : null, max = t.EstimatedPriceUzsMax is > 0 ? t.EstimatedPriceUzsMax : null;
        if (min > max) (min, max) = (max, min);
        return new TechPackDraft(t.GarmentType, target, t.Silhouette, fabrics, t.SizeRange, t.Quantity is > 0 ? t.Quantity : null,
            t.ConstructionDetails, work, complexity, t.ComplexityReason, min, max, t.PriceReasoning, t.MissingInfo);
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

    private static readonly object NullableStr = new { type = new[] { "string", "null" } };

    private static readonly object TechPackSchema = new Dictionary<string, object>
    {
        ["type"] = "object",
        ["additionalProperties"] = false,
        ["required"] = new[] { "garmentType", "targetGroup", "silhouette", "fabrics", "sizeRange", "quantity", "constructionDetails",
            "requiredWork", "complexity", "complexityReason", "estimatedPriceUzsMin", "estimatedPriceUzsMax", "priceReasoning", "missingInfo" },
        ["properties"] = new Dictionary<string, object>
        {
            ["garmentType"] = NullableStr,
            ["targetGroup"] = NullableStr, // ayollar | erkaklar | bolalar | uniseks (normalized in Sanitize)
            ["silhouette"] = NullableStr,
            ["fabrics"] = new
            {
                type = "array",
                items = new Dictionary<string, object>
                {
                    ["type"] = "object",
                    ["additionalProperties"] = false,
                    ["required"] = new[] { "name", "composition", "purpose" },
                    ["properties"] = new Dictionary<string, object>
                    {
                        ["name"] = new { type = "string" },
                        ["composition"] = NullableStr,
                        ["purpose"] = new { type = "string", @enum = FashionVocabulary.FabricPurposes },
                    },
                },
            },
            ["sizeRange"] = NullableStr,
            ["quantity"] = new { type = new[] { "integer", "null" } },
            ["constructionDetails"] = StrArr,
            ["requiredWork"] = new { type = "array", items = new { type = "string", @enum = FashionVocabulary.RequiredWorkTypes } },
            ["complexity"] = new { type = "string", @enum = FashionVocabulary.ComplexityLevels },
            ["complexityReason"] = new { type = "string" },
            ["estimatedPriceUzsMin"] = new { type = new[] { "number", "null" } },
            ["estimatedPriceUzsMax"] = new { type = new[] { "number", "null" } },
            ["priceReasoning"] = new { type = "string" },
            ["missingInfo"] = StrArr,
        },
    };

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
        ["techPack"] = TechPackSchema,
    }, ["title", "category", "summary", "deliverables", "requiredFiles", "skills", "suggestedBudgetUzs", "suggestedDeadlineDays", "tags", "openQuestions", "techPack"]);

    private static readonly object StyleSchema = new Dictionary<string, object>
    {
        ["type"] = "object",
        ["additionalProperties"] = false,
        ["required"] = new[] { "workType", "garmentType", "silhouette", "styleKeywords", "techniques" },
        ["properties"] = new Dictionary<string, object>
        {
            ["workType"] = new { type = "string", @enum = FashionVocabulary.PortfolioWorkTypes },
            ["garmentType"] = NullableStr,
            ["silhouette"] = NullableStr,
            ["styleKeywords"] = StrArr,
            ["techniques"] = StrArr,
        },
    };

    private static readonly Dictionary<string, JsonElement> TagSchema = Schema(new Dictionary<string, object>
    {
        ["tags"] = StrArr,
        ["description"] = new { type = "string" },
        ["style"] = StyleSchema,
    }, ["tags", "description", "style"]);

    private sealed record TzDto(string Title, string Category, string Summary, List<string> Deliverables, List<string> RequiredFiles,
        List<string> Skills, decimal? SuggestedBudgetUzs, int? SuggestedDeadlineDays, List<string> Tags, List<string> OpenQuestions,
        TechPackDto? TechPack);

    private sealed record FabricDto(string Name, string? Composition, string Purpose);

    private sealed record TechPackDto(string? GarmentType, string? TargetGroup, string? Silhouette, List<FabricDto> Fabrics, string? SizeRange,
        int? Quantity, List<string> ConstructionDetails, List<string> RequiredWork, string Complexity, string ComplexityReason,
        decimal? EstimatedPriceUzsMin, decimal? EstimatedPriceUzsMax, string PriceReasoning, List<string> MissingInfo);

    private static readonly Dictionary<string, JsonElement> RankSchema = Schema(new Dictionary<string, object>
    {
        ["matches"] = new
        {
            type = "array",
            items = new Dictionary<string, object>
            {
                ["type"] = "object",
                ["additionalProperties"] = false,
                ["required"] = new[] { "designerId", "matchScore", "reason" },
                ["properties"] = new Dictionary<string, object>
                {
                    ["designerId"] = new { type = "string" },
                    ["matchScore"] = new { type = "integer" },
                    ["reason"] = new { type = "string" },
                },
            },
        },
    }, ["matches"]);

    private sealed record RankDto(List<RankItemDto> Matches);

    private sealed record RankItemDto(string DesignerId, int MatchScore, string Reason);

    private sealed record TagDto(List<string> Tags, string Description, StyleDto? Style);

    private sealed record StyleDto(string WorkType, string? GarmentType, string? Silhouette, List<string> StyleKeywords, List<string> Techniques);
}
