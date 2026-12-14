using System.Globalization;
using System.Text.RegularExpressions;

namespace Fashire.Modules.AiAssistant;

/// <summary>Offline fallback: deterministic keyword rules (Uzbek / Russian / English). Used when no API key is set or the AI call fails.</summary>
public sealed partial class KeywordAiAssistant : IAiAssistant
{
    private static readonly (string Tag, string[] Keys)[] Rules =
    [
        ("#eskiz", ["eskiz", "chizma", "sketch", "эскиз", "rasm chiz"]),
        ("#lekala", ["lekala", "лекал", "pattern", "andoza", "qolip"]),
        ("#3d", ["3d", "clo3d", "clo 3d", "marvelous", "browzwear", "3д"]),
        ("#techpack", ["tech pack", "techpack", "texpak", "техпак", "spetsifikatsiya"]),
        ("#konstruktor", ["konstruk", "конструк", "o'lcham", "razmer", "размер", "grading", "gradatsiya"]),
        ("#tayyor-mahsulot", ["tayyor", "намуна", "namuna", "sample", "obrazets", "образец"]),
        ("#tikuv", ["tik", "шить", "пошив", "sew"]),
        ("#ayollar", ["ayol", "женск", "women", "qizlar"]),
        ("#erkaklar", ["erkak", "мужск", "men's", "menswear"]),
        ("#bolalar", ["bola", "детск", "kids", "maktab"]),
        ("#milliy", ["milliy", "atlas", "adras", "chopon", "национал"]),
        ("#ko'ylak", ["ko'ylak", "koylak", "плать", "dress"]),
        ("#kostyum", ["kostyum", "костюм", "suit", "pidjak", "пиджак"]),
        ("#ustki-kiyim", ["kurtka", "palto", "куртк", "пальто", "coat", "jacket"]),
        ("#sport", ["sport", "спорт", "futbolka", "hoodie", "xudi"]),
        ("#korporativ", ["forma", "uniform", "униформ", "korporativ"]),
        ("#kelinlik", ["kelin", "свадеб", "wedding"]),
        ("#trikotaj", ["trikotaj", "трикотаж", "knit"]),
        ("#print", ["print", "принт", "logo", "naqsh"]),
    ];

    public Task<StructuredTz> GenerateTzAsync(string rawText, byte[]? image = null, string? contentType = null, CancellationToken ct = default)
    {
        var text = rawText.Trim();
        var lower = text.ToLowerInvariant();
        var tags = Match(lower);

        var deliverables = new List<string>();
        var files = new List<string>();
        var skills = new List<string>();
        if (tags.Contains("#eskiz")) { deliverables.Add("Rangli eskiz (old va orqa ko'rinish)"); files.Add("PNG/JPG yoki PDF"); skills.Add("Fashion illustration"); }
        if (tags.Contains("#lekala") || tags.Contains("#konstruktor")) { deliverables.Add("Lekala (asosiy o'lcham + gradatsiya)"); files.Add("DXF/PLT yoki PDF 1:1"); skills.Add("Konstruktorlik"); }
        if (tags.Contains("#3d")) { deliverables.Add("3D model va renderlar"); files.Add("CLO3D (.zprj) + render PNG"); skills.Add("CLO3D / 3D modellashtirish"); }
        if (tags.Contains("#techpack")) { deliverables.Add("Tech pack (o'lchamlar jadvali, materiallar, tikuv ko'rsatmalari)"); files.Add("PDF/XLSX"); skills.Add("Tech pack tayyorlash"); }
        if (deliverables.Count == 0) { deliverables.Add("Dizayn eskizi va texnik tavsif"); files.Add("PDF yoki PNG"); skills.Add("Moda dizayni"); }

        var title = FirstSentence(text);
        var questions = new List<string>();
        var budget = ParseBudget(lower);
        var days = ParseDays(lower);
        if (budget is null) questions.Add("Taxminiy byudjet qancha (so'mda)?");
        if (days is null) questions.Add("Ish qancha kunda tayyor bo'lishi kerak?");
        if (!Regex.IsMatch(lower, @"\b(xs|s|m|l|xl|xxl|\d{2})\b")) questions.Add("Qaysi o'lchamlar (razmerlar) kerak?");
        if (!lower.Contains("mato") && !lower.Contains("ткан") && !lower.Contains("fabric")) questions.Add("Mato turi va tarkibi ma'lummi?");
        if (image is { Length: > 0 }) questions.Add("Referens rasm saqlandi, lekin AI kalitsiz rejimda tahlil qilinmadi: siluet va detallarni matnda yozing.");

        var techPack = BuildTechPackLower(lower);
        foreach (var t in techPack.RequiredWork.SelectMany(w => FashionVocabulary.WorkTags[w]).Take(2))
            if (!tags.Contains(t)) tags.Add(t);
        if (FashionVocabulary.Garments.FirstOrDefault(g => g.Key == FashionVocabulary.GarmentKey(techPack.GarmentType)) is { Tag: { } gTag } && !tags.Contains(gTag))
            tags.Add(gTag);

        return Task.FromResult(new StructuredTz(title, tags.FirstOrDefault()?.TrimStart('#') ?? "dizayn", text, deliverables, files, skills,
            budget, days, tags, questions, "keyword-fallback", techPack));
    }

    /// <summary>Deterministic tech pack draft from keywords. Anything not found in the text stays null and goes to MissingInfo.</summary>
    public static TechPackDraft BuildTechPack(string text)
    {
        var lower = text.ToLowerInvariant();
        return BuildTechPackLower(lower);
    }

    private static TechPackDraft BuildTechPackLower(string lower)
    {
        var target = FashionVocabulary.Targets.FirstOrDefault(t => FashionVocabulary.HasAny(lower, t.Keys)).Name;
        var garment = FashionVocabulary.Garments.FirstOrDefault(g => FashionVocabulary.HasAny(lower, g.Keys));
        string? garmentType = garment.Key is null ? null
            : target is null || garment.Key is "kelinlik" or "maktab-formasi" ? garment.Name : $"{target} {garment.Possessive}";
        if (garment.Key is "kelinlik") target ??= "ayollar";
        if (garment.Key is "maktab-formasi") target ??= "bolalar";

        var silhouette = FashionVocabulary.Silhouettes.FirstOrDefault(x => FashionVocabulary.HasAny(lower, x.Keys)).Name;

        var fabrics = new List<FabricSpec>();
        foreach (var f in FashionVocabulary.Fabrics.Where(f => FashionVocabulary.HasAny(lower, f.Keys)))
        {
            var key = f.Keys.First(k => FashionVocabulary.Has(lower, k));
            var m = Regex.Match(lower, @"(\d{1,3})\s*%\s*" + Regex.Escape(key));
            fabrics.Add(new FabricSpec(f.Name, m.Success ? $"{m.Groups[1].Value}% {f.Name}" : null, f.Purpose));
        }

        var size = SizeRangeRegex().Match(lower);
        string? sizeRange = size.Success ? $"{size.Groups[1].Value.ToUpperInvariant()}–{size.Groups[2].Value.ToUpperInvariant()}" : null;
        var qty = QuantityRegex().Match(lower);
        int? quantity = qty.Success && int.TryParse(qty.Groups[1].Value, out var q) && q > 0 ? q : null;

        var details = FashionVocabulary.ConstructionDetails.Where(d => FashionVocabulary.HasAny(lower, d.Keys)).Select(d => d.Name).ToList();
        var work = FashionVocabulary.WorkKeys.Where(w => FashionVocabulary.HasAny(lower, w.Keys)).Select(w => w.Work).ToList();
        if (work.Count == 0) work.Add("eskiz");

        // Complexity: amount of work + construction details + inherently complex garments / techniques.
        var reasons = new List<string>();
        var points = work.Count + details.Count;
        if (garment.Key is "kelinlik" or "palto" or "kostyum" or "chopon") { points += 2; reasons.Add($"{garment.Name} murakkab konstruksiyali kiyim"); }
        if (details.Any(d => d.StartsWith("kashta") || d.StartsWith("burma"))) { points += 2; reasons.Add("qo'l mehnati talab qiladigan bezaklar bor"); }
        if (sizeRange is not null && work.Contains("gradatsiya")) { points += 1; reasons.Add($"{sizeRange} o'lchamlarga gradatsiya"); }
        if (quantity is >= 50) { points += 1; reasons.Add($"{quantity} dona partiya uchun texnologik aniqlik kerak"); }
        var complexity = points >= 7 ? "Murakkab" : points >= 4 ? "O'rta" : "Oddiy";
        var complexityReason = reasons.Count > 0
            ? char.ToUpperInvariant(reasons[0][0]) + string.Join(", ", reasons)[1..] + "."
            : $"{work.Count} turdagi ish, maxsus murakkablik belgilari topilmadi.";

        var price = FashionVocabulary.EstimatePrice(work, complexity);
        var priceReasoning = price is null ? "Narxni baholash uchun ish turi aniq emas."
            : $"Taxmin (O'zbekiston bozori): {string.Join(" + ", work.Select(w => $"{w} ~{Som(FashionVocabulary.BasePriceUzs[w])}"))} so'm, " +
              $"murakkablik \"{complexity}\" koeffitsiyenti bilan. Yakuniy narxni dizayner arizasida belgilaydi.";

        var missing = new List<string>();
        if (garmentType is null) missing.Add("Kiyim turi aniq ko'rsatilmagan");
        if (target is null) missing.Add("Kim uchun (ayollar / erkaklar / bolalar) ko'rsatilmagan");
        if (silhouette is null) missing.Add("Siluet ko'rsatilmagan");
        if (fabrics.Count == 0) missing.Add("Mato tanlanmagan");
        else if (fabrics.All(f => f.Composition is null)) missing.Add("Mato tarkibi (masalan, 80% jun) ko'rsatilmagan");
        if (sizeRange is null) missing.Add("O'lchamlar oralig'i ko'rsatilmagan");
        if (!lower.Contains("jadval") && !lower.Contains("табел") && !lower.Contains("size chart")) missing.Add("O'lchamlar jadvali (tabel mer) berilmagan");
        if (quantity is null) missing.Add("Partiya hajmi (necha dona) ko'rsatilmagan");
        if (details.Count == 0) missing.Add("Konstruktiv detallar (yoqa, yeng, cho'ntak, zastyojka) ko'rsatilmagan");

        return new TechPackDraft(garmentType, target, silhouette, fabrics, sizeRange, quantity, details, work, complexity, complexityReason,
            price?.Min, price?.Max, priceReasoning, missing);
    }

    public Task<ImageTagResult> TagImageAsync(byte[] image, string contentType, string? title, string? description, CancellationToken ct = default)
    {
        var tags = Match($"{title} {description}".ToLowerInvariant());
        if (tags.Count == 0) tags.Add("#eskiz");
        var desc = string.IsNullOrWhiteSpace(description) ? $"{title ?? "Portfolio ishi"} ({string.Join(", ", tags)})" : description!;
        return Task.FromResult(new ImageTagResult(tags, desc, "keyword-fallback", InferStyle($"{title} {description}", tags)));
    }

    /// <summary>Fallback ranking: the deterministic prefilter order, with a reason built from the candidate's facts.</summary>
    public Task<IReadOnlyList<DesignerRanking>> RankDesignersAsync(StructuredTz tz, IReadOnlyList<DesignerCandidate> candidates, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DesignerRanking>>(candidates
            .OrderByDescending(c => c.PrefilterScore).ThenByDescending(c => c.Rating)
            .Take(3)
            .Select(c => new DesignerRanking(c.DesignerId, c.PrefilterMatchScore, BuildReason(tz, c), "keyword-fallback"))
            .ToList());

    /// <summary>Template reason, e.g. "Portfolioda 3 ta paltoga oid ishi bor; lekala, gradatsiya bo'yicha 4 ta ishi, 2 tasi platformada tasdiqlangan…".</summary>
    public static string BuildReason(StructuredTz tz, DesignerCandidate c)
    {
        var parts = new List<string>();
        var garment = tz.TechPack?.GarmentType;
        if (c.GarmentWorks > 0 && garment is not null) parts.Add($"Portfolioda {c.GarmentWorks} ta \"{garment}\"ga yaqin ishi bor");
        var garmentKey = FashionVocabulary.GarmentKey(garment);
        var skills = c.MatchedSkills.Where(s => !s.StartsWith('#') && s != garmentKey).ToList();
        if (skills.Count > 0)
        {
            var verified = c.VerifiedRelevantWorks > 0 ? $", {c.VerifiedRelevantWorks} tasi platformada tasdiqlangan" : "";
            parts.Add($"{string.Join(", ", skills)} bo'yicha {c.RelevantWorks} ta ishi{verified}");
        }
        else if (c.RelevantWorks > 0) parts.Add($"mavzuga oid {c.RelevantWorks} ta ishi bor");
        if (c.StyleKeywords.Count > 0) parts.Add($"uslubi: {string.Join(", ", c.StyleKeywords.Take(3))}");
        if (c.RatingCount > 0) parts.Add($"mijozlar bahosi {c.Rating:0.0}/5");
        if (c.IsPro) parts.Add("PRO dizayner");
        if (parts.Count == 0) parts.Add("Profil buyurtma talablariga qisman mos");
        var text = string.Join("; ", parts);
        return char.ToUpperInvariant(text[0]) + text[1..] + (garment is null ? "." : $" — siz so'ragan {garment} uchun mos tajriba.");
    }

    /// <summary>Style profile from text + tags (no vision). Used by the fallback, the seeder and verified works.</summary>
    public static StyleProfile InferStyle(string text, IEnumerable<string> tags)
    {
        var tagList = tags.ToList();
        var lower = $"{text} {string.Join(' ', tagList)}".ToLowerInvariant();
        var workType = tagList.Contains("#lekala") || tagList.Contains("#konstruktor") ? "lekala"
            : tagList.Contains("#3d") ? "3d"
            : tagList.Contains("#techpack") ? "tech-pack"
            : tagList.Contains("#tayyor-mahsulot") || tagList.Contains("#tikuv") ? "tayyor-mahsulot"
            : "eskiz";
        var tp = BuildTechPackLower(lower);
        var keywords = FashionVocabulary.StyleKeywords.Where(k => FashionVocabulary.HasAny(lower, k.Keys)).Select(k => k.Name).Take(6).ToList();
        var techniques = FashionVocabulary.Techniques.Where(k => FashionVocabulary.HasAny(lower, k.Keys)).Select(k => k.Name).Take(6).ToList();
        return new StyleProfile(workType, tp.GarmentType, tp.Silhouette, keywords, techniques);
    }

    internal static string Som(decimal v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', ' ');

    private static List<string> Match(string lower) =>
        Rules.Where(r => r.Keys.Any(lower.Contains)).Select(r => r.Tag).Distinct().ToList();

    private static string FirstSentence(string text)
    {
        var s = text.Split(['.', '!', '?', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? text;
        return s.Length > 80 ? s[..80].TrimEnd() + "…" : s;
    }

    internal static decimal? ParseBudget(string lower)
    {
        var m = MlnRegex().Match(lower);
        if (m.Success && decimal.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var mln))
            return mln * 1_000_000m;
        m = SumRegex().Match(lower);
        if (m.Success && decimal.TryParse(Regex.Replace(m.Groups[1].Value, @"[\s.,]", ""), out var sum) && sum >= 10_000)
            return sum;
        return null;
    }

    internal static int? ParseDays(string lower)
    {
        var m = DaysRegex().Match(lower);
        if (m.Success && int.TryParse(m.Groups[1].Value, out var d)) return m.Groups[2].Value.StartsWith("haft") || m.Groups[2].Value.StartsWith("нед") ? d * 7 : d;
        return null;
    }

    [GeneratedRegex(@"(?<![\p{L}\d])(\d{2}|xxs|xs|s|m|l|xl|xxl|3xl)\s*(?:[-–—]|dan)\s*(\d{2}|xs|s|m|l|xl|xxl|3xl)(?![\p{L}\d])")]
    private static partial Regex SizeRangeRegex();
    [GeneratedRegex(@"(\d{1,6})\s*(?:dona|шт|pcs|nusxa)")]
    private static partial Regex QuantityRegex();
    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s*(?:mln|million|млн)")]
    private static partial Regex MlnRegex();
    [GeneratedRegex(@"(\d[\d\s.,]{3,})\s*(?:so'm|som|сум|uzs)")]
    private static partial Regex SumRegex();
    [GeneratedRegex(@"(\d{1,3})\s*(kun|день|дн|days?|hafta|нед)")]
    private static partial Regex DaysRegex();
}
