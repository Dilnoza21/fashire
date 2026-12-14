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

    public Task<StructuredTz> GenerateTzAsync(string rawText, CancellationToken ct = default)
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

        return Task.FromResult(new StructuredTz(title, tags.FirstOrDefault()?.TrimStart('#') ?? "dizayn", text, deliverables, files, skills,
            budget, days, tags, questions, "keyword-fallback"));
    }

    public Task<ImageTagResult> TagImageAsync(byte[] image, string contentType, string? title, string? description, CancellationToken ct = default)
    {
        var tags = Match($"{title} {description}".ToLowerInvariant());
        if (tags.Count == 0) tags.Add("#eskiz");
        var desc = string.IsNullOrWhiteSpace(description) ? $"{title ?? "Portfolio ishi"} ({string.Join(", ", tags)})" : description!;
        return Task.FromResult(new ImageTagResult(tags, desc, "keyword-fallback"));
    }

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

    [GeneratedRegex(@"(\d+(?:[.,]\d+)?)\s*(?:mln|million|млн)")]
    private static partial Regex MlnRegex();
    [GeneratedRegex(@"(\d[\d\s.,]{3,})\s*(?:so'm|som|сум|uzs)")]
    private static partial Regex SumRegex();
    [GeneratedRegex(@"(\d{1,3})\s*(kun|день|дн|days?|hafta|нед)")]
    private static partial Regex DaysRegex();
}
