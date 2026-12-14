using System.Text.RegularExpressions;

namespace Fashire.Modules.AiAssistant;

/// <summary>
/// Fashion domain vocabulary shared by the Claude adapter (allowed values), the keyword fallback (detection rules)
/// and designer matching (garment keys). Uzbek (Latin) display values; keys also cover Russian / English spellings.
/// </summary>
public static class FashionVocabulary
{
    public static readonly string[] RequiredWorkTypes =
        ["eskiz", "lekala", "gradatsiya", "tech-pack", "3d-model", "namuna-tikish", "texnologik-karta"];

    public static readonly string[] ComplexityLevels = ["Oddiy", "O'rta", "Murakkab"];
    public static readonly string[] TargetGroups = ["ayollar", "erkaklar", "bolalar", "uniseks"];
    public static readonly string[] FabricPurposes = ["asosiy mato", "astar", "dublerin", "qo'shimcha mato"];

    /// <summary>Required work → portfolio tags that prove the skill.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> WorkTags = new Dictionary<string, string[]>
    {
        ["eskiz"] = ["#eskiz"],
        ["lekala"] = ["#lekala", "#konstruktor"],
        ["gradatsiya"] = ["#lekala", "#konstruktor"],
        ["tech-pack"] = ["#techpack"],
        ["3d-model"] = ["#3d"],
        ["namuna-tikish"] = ["#tayyor-mahsulot", "#tikuv"],
        ["texnologik-karta"] = ["#techpack", "#konstruktor"],
    };

    /// <summary>Garments: canonical key, nominative, possessive form (for "ayollar paltosi"), detection keys, tag.</summary>
    public static readonly (string Key, string Name, string Possessive, string[] Keys, string Tag)[] Garments =
    [
        ("kelinlik", "kelinlik ko'ylagi", "kelinlik ko'ylagi", ["kelinlik", "kelin ko'ylak", "свадеб", "wedding dress"], "#kelinlik"),
        ("maktab-formasi", "maktab formasi", "maktab formasi", ["maktab forma", "школьн", "school uniform"], "#korporativ"),
        ("palto", "palto", "paltosi", ["palto", "пальто", "coat", "trench", "trenç"], "#ustki-kiyim"),
        ("kurtka", "kurtka", "kurtkasi", ["kurtka", "куртк", "jacket", "parka", "bomber", "puxovik", "пуховик"], "#ustki-kiyim"),
        ("chopon", "chopon", "choponi", ["chopon", "чапан", "to'n "], "#milliy"),
        ("sport-kiyim", "sport kiyim", "sport kiyimi", ["sport", "спорт", "hoodie", "xudi", "leggings", "trening"], "#sport"),
        ("kostyum", "kostyum", "kostyumi", ["kostyum", "костюм", "suit", "pidjak", "пиджак", "blazer"], "#kostyum"),
        ("forma", "forma", "formasi", ["forma", "uniform", "униформ", "spetsodejda", "спецодежд"], "#korporativ"),
        ("ko'ylak", "ko'ylak", "ko'ylagi", ["ko'ylak", "koylak", "плать", "dress", "sarafan"], "#ko'ylak"),
        ("bluzka", "bluzka", "bluzkasi", ["bluzka", "блузк", "blouse", "rubashka", "рубашк", "shirt"], "#ko'ylak"),
        ("shim", "shim", "shimi", ["shim", "брюк", "trousers", "pants", "jinsi", "джинс"], "#kostyum"),
        ("yubka", "yubka", "yubkasi", ["yubka", "юбк", "skirt"], "#ko'ylak"),
        ("futbolka", "futbolka", "futbolkasi", ["futbolka", "футболк", "t-shirt", "polo"], "#trikotaj"),
    ];

    public static readonly (string Name, string[] Keys)[] Targets =
    [
        ("bolalar", ["bola", "детск", "kids", "maktab", "o'quvchi", "chaqaloq"]),
        ("ayollar", ["ayol", "женск", "women", "qizlar", "kelin", "ladies"]),
        ("erkaklar", ["erkak", "мужск", "men's", "menswear", "yigit"]),
        ("uniseks", ["uniseks", "унисекс", "unisex"]),
    ];

    public static readonly (string Name, string[] Keys)[] Silhouettes =
    [
        ("oversize", ["oversize", "оверсайз", "katta bichim"]),
        ("A-siluet", ["a-siluet", "a siluet", "trapetsiya", "трапец", "a-line"]),
        ("to'g'ri", ["to'g'ri siluet", "to'g'ri bichim", "прям", "straight"]),
        ("yarim yopishgan (priталенный)", ["priталенный", "приталенн", "pritalen", "belga yopishgan", "yarim yopishgan", "fitted"]),
        ("keng", ["keng bichim", "свобод", "loose"]),
        ("kokon", ["kokon", "кокон", "cocoon"]),
    ];

    public static readonly (string Name, string[] Keys, string Purpose)[] Fabrics =
    [
        ("dublerin", ["dublerin", "дублерин", "flizelin", "флизелин", "interfacing"], "dublerin"),
        ("astar mato", ["astar", "подклад", "lining"], "astar"),
        ("kashemir", ["kashemir", "кашемир", "cashmere"], "asosiy mato"),
        ("jun mato", ["jun", "шерст", "wool", "drap", "драп"], "asosiy mato"),
        ("paxta mato", ["paxta", "хлоп", "cotton", "sitets", "ситец"], "asosiy mato"),
        ("ipak", ["ipak", "шёлк", "шелк", "silk"], "asosiy mato"),
        ("atlas", ["atlas", "атлас"], "asosiy mato"),
        ("adras", ["adras", "адрас"], "asosiy mato"),
        ("shifon", ["shifon", "шифон", "chiffon"], "asosiy mato"),
        ("trikotaj", ["trikotaj", "трикотаж", "knit", "futer", "футер"], "asosiy mato"),
        ("kostyumbop mato", ["kostyumbop", "костюмн", "gabardin", "габардин"], "asosiy mato"),
        ("denim", ["denim", "деним", "jinsi mato"], "asosiy mato"),
        ("to'r (fatin)", ["fatin", "фатин", "to'r mato", "guipure", "гипюр", "gipyur"], "qo'shimcha mato"),
    ];

    public static readonly (string Name, string[] Keys)[] ConstructionDetails =
    [
        ("yoqa (latskan/stoyka)", ["yoqa", "воротн", "lacan", "lackan", "лацкан", "collar", "stoyka"]),
        ("kapyushon", ["kapyushon", "капюшон", "hood"]),
        ("yeng (reglan/o'tqazma)", ["yengi", "yenglar", "yeng uzun", "yeng kalta", "рукав", "sleeve", "reglan", "реглан"]),
        ("cho'ntaklar", ["cho'ntak", "chontak", "карман", "pocket"]),
        ("zastyojka (molniya/tugma)", ["zastyojka", "застёжк", "застежк", "molniya", "молни", "zamok", "tugma", "пуговиц", "button", "zipper"]),
        ("kamar/belbog'", ["kamar", "belbog'", "пояс", "belt"]),
        ("astar bilan ishlov", ["astarli", "на подкладке", "lined"]),
        ("burma/drapirovka", ["drapirovka", "драпиров", "burma", "складк", "plisse", "плиссе"]),
        ("kashta/naqsh", ["kashta", "вышив", "embroider", "naqsh", "zardo'zi"]),
        ("tikuv turlari (overlok, bezak chok)", ["overlok", "оверлок", "chok", "строчк", "tikuv turi"]),
    ];

    public static readonly (string Work, string[] Keys)[] WorkKeys =
    [
        ("eskiz", ["eskiz", "эскиз", "sketch", "chizma", "rasm chiz"]),
        ("lekala", ["lekala", "лекал", "pattern", "andoza", "qolip", "konstruksiya", "конструкц"]),
        ("gradatsiya", ["gradatsiya", "градац", "grading", "razmerlarga", "o'lchamlarga ko'paytir"]),
        ("tech-pack", ["tech pack", "techpack", "tech-pack", "texpak", "техпак"]),
        ("3d-model", ["3d", "clo3d", "clo 3d", "marvelous", "browzwear", "3д"]),
        ("namuna-tikish", ["namuna tik", "namunasini tik", "образец", "sample", "obrazets", "namuna kerak"]),
        ("texnologik-karta", ["texnologik karta", "texnologik kartа", "технологическ", "tex karta", "texkarta"]),
    ];

    public static readonly string[] PortfolioWorkTypes = ["eskiz", "lekala", "3d", "tech-pack", "tayyor-mahsulot"];

    public static readonly (string Name, string[] Keys)[] StyleKeywords =
    [
        ("minimalizm", ["minimal", "минимал", "sodda", "lakonik"]),
        ("milliy naqsh", ["milliy", "atlas", "adras", "ikat", "suzani", "национал", "chopon"]),
        ("streetwear", ["streetwear", "street", "уличн", "oversize", "xudi", "hoodie"]),
        ("klassik", ["klassik", "классич", "classic", "kostyum", "biznes"]),
        ("romantik", ["romantik", "романт", "kelinlik", "to'r", "fatin", "volan"]),
        ("sport-shik", ["sport", "спорт", "athleisure", "trening"]),
        ("ofis uslubi", ["ofis", "офис", "korporativ", "forma", "uniform"]),
        ("avangard", ["avangard", "авангард", "eksperimental", "dekonstruk"]),
        ("bolalarbop", ["bola", "детск", "kids", "maktab"]),
        ("kundalik (casual)", ["casual", "kundalik", "повседнев"]),
        ("tashqi kiyim estetikasi", ["palto", "kurtka", "trench", "parka", "пальто"]),
    ];

    public static readonly (string Name, string[] Keys)[] Techniques =
    [
        ("drapirovka", ["drapirovka", "драпиров", "drape"]),
        ("kashtachilik", ["kashta", "вышив", "embroider", "zardo'z"]),
        ("atlas bilan ishlash", ["atlas", "адрас", "adras", "ikat"]),
        ("plisse va burmalar", ["plisse", "плиссе", "burma", "складк"]),
        ("stejka (kvilting)", ["stejka", "стежк", "quilt", "kvilting", "puxovik"]),
        ("gradatsiya", ["gradatsiya", "градац", "grading"]),
        ("lekala konstruksiyasi", ["lekala", "лекал", "konstruk", "andoza"]),
        ("3D simulyatsiya (CLO3D)", ["clo3d", "clo 3d", "3d", "marvelous", "render"]),
        ("qo'lda chizish (illustratsiya)", ["eskiz", "эскиз", "illustr", "akvarel", "marker"]),
        ("print va naqsh dizayni", ["print", "принт", "naqsh", "sublimats"]),
        ("trikotaj bilan ishlash", ["trikotaj", "трикотаж", "knit", "futer"]),
        ("tech pack hujjatlash", ["tech pack", "techpack", "texnologik karta", "технологическ"]),
    ];

    /// <summary>Indicative Uzbekistan market prices per work type (so'm), used for the fallback estimate and as guidance for Claude.</summary>
    public static readonly IReadOnlyDictionary<string, decimal> BasePriceUzs = new Dictionary<string, decimal>
    {
        ["eskiz"] = 300_000m, ["lekala"] = 800_000m, ["gradatsiya"] = 400_000m, ["tech-pack"] = 600_000m,
        ["3d-model"] = 1_200_000m, ["namuna-tikish"] = 700_000m, ["texnologik-karta"] = 400_000m,
    };

    /// <summary>
    /// Keyword test on lower-cased text. Short keys (≤ 5 chars) must start a word, so "shim" does not match "ishim"
    /// and "jun" does not match "junior"-like fragments; Uzbek suffixes after the key are still allowed ("shimlar").
    /// </summary>
    public static bool Has(string lower, string key) =>
        key.Length > 5 ? lower.Contains(key, StringComparison.Ordinal)
                       : Regex.IsMatch(lower, @"(?<![\p{L}'])" + Regex.Escape(key), RegexOptions.CultureInvariant);

    public static bool HasAny(string lower, IEnumerable<string> keys) => keys.Any(k => Has(lower, k));

    /// <summary>Canonical garment key ("ayollar kuzgi paltosi" → "palto"), or null.</summary>
    public static string? GarmentKey(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var lower = text.ToLowerInvariant();
        foreach (var g in Garments)
            if (Has(lower, g.Key.Replace('-', ' ')) || HasAny(lower, g.Keys)) return g.Key;
        return null;
    }

    /// <summary>Price range for the given work: sum of base prices × complexity, ±20–30%, rounded to 50 000 so'm.</summary>
    public static (decimal Min, decimal Max)? EstimatePrice(IEnumerable<string> requiredWork, string complexity)
    {
        var sum = requiredWork.Distinct().Sum(w => BasePriceUzs.GetValueOrDefault(w));
        if (sum <= 0) return null;
        var k = complexity switch { "Murakkab" => 2.0m, "O'rta" => 1.4m, _ => 1.0m };
        static decimal Round(decimal v) => Math.Round(v / 50_000m, MidpointRounding.AwayFromZero) * 50_000m;
        return (Round(sum * k * 0.8m), Round(sum * k * 1.3m));
    }
}
