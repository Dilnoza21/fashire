using System.Text;
using System.Text.RegularExpressions;

namespace Fashire.Modules.Chat.Services;

public sealed record AntiLeakResult(bool IsBlocked, string? Rule, string? Reason)
{
    public static readonly AntiLeakResult Clean = new(false, null, null);
}

/// <summary>
/// Detects attempts to move the conversation off-platform: phone numbers (+998…, 90 123 45 67, spelled-out digits),
/// bank cards (16 digits, 8600 / 9860 prefixes), @usernames, e-mails, links (http, www, t.me…) and messenger names.
/// Pure and allocation-light (compiled regexes) so it runs well under the 50 ms budget.
/// </summary>
public static partial class AntiLeakFilter
{
    public static AntiLeakResult Check(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return AntiLeakResult.Clean;
        var t = text.Normalize(NormalizationForm.FormKC);

        if (Email().IsMatch(t)) return Block("email", "Elektron pochta manzilini yuborish taqiqlangan");
        if (Link().IsMatch(t)) return Block("link", "Tashqi havolalar (sayt, Telegram, Instagram) taqiqlangan");
        if (Username().IsMatch(t)) return Block("username", "@username (Telegram/Instagram) yuborish taqiqlangan");
        if (Messenger().IsMatch(t)) return Block("messenger", "Boshqa messenjerlarga o'tishni taklif qilish taqiqlangan");
        if (CardPrefix().IsMatch(t)) return Block("card", "Bank karta raqamini yuborish taqiqlangan. To'lov faqat platforma orqali");
        if (UzPhonePrefix().IsMatch(t)) return Block("phone", "Telefon raqam yuborish taqiqlangan");

        foreach (Match m in DigitRun().Matches(t))
        {
            var digits = m.Value.Count(char.IsDigit);
            if (digits is >= 7 and < 13 && IsMoneyAmount(t, m)) continue;
            if (digits >= 13) return Block("card", "Bank karta raqamini yuborish taqiqlangan. To'lov faqat platforma orqali");
            if (digits >= 7) return Block("phone", "Telefon raqam yuborish taqiqlangan");
        }

        if (HasSpelledNumber(t)) return Block("spelled_phone", "So'z bilan yozilgan raqamlar (telefon) taqiqlangan");
        return AntiLeakResult.Clean;
    }

    /// <summary>"1 500 000 so'm", "2.000.000", "1500000 сум" are prices, not phones.</summary>
    private static bool IsMoneyAmount(string text, Match m)
    {
        var after = text.AsSpan(m.Index + m.Length).TrimStart();
        if (CurrencyWord().IsMatch(after.Length > 12 ? after[..12].ToString() : after.ToString())) return true;
        return ThousandsGrouped().IsMatch(m.Value.Trim()) && m.Value.TrimEnd().EndsWith("000");
    }

    private static AntiLeakResult Block(string rule, string reason) => new(true, rule, reason);

    // ---- spelled-out numbers: "to'qson bir bir ikki uch ..." / "девять ноль один ..." ----
    private static readonly HashSet<string> NumberWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "nol", "bir", "ikki", "uch", "to'rt", "tort", "besh", "olti", "yetti", "sakkiz", "to'qqiz", "toqqiz",
        "o'n", "on", "yigirma", "o'ttiz", "ottiz", "qirq", "ellik", "oltmish", "yetmish", "sakson", "to'qson", "toqson", "yuz",
        "ноль", "нол", "один", "одна", "два", "две", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять", "десять",
        "двадцать", "тридцать", "сорок", "пятьдесят", "шестьдесят", "семьдесят", "восемьдесят", "девяносто", "сто",
        "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine",
    };

    private static bool HasSpelledNumber(string text)
    {
        var normalized = text.Replace('‘', '\'').Replace('’', '\'').Replace('`', '\'').Replace('ʻ', '\'').Replace('ʼ', '\'');
        var run = 0;
        foreach (var token in WordToken().Matches(normalized).Select(m => m.Value))
        {
            if (NumberWords.Contains(token) || token.All(char.IsDigit)) { if (++run >= 6) return true; }
            else run = 0;
        }
        return false;
    }

    [GeneratedRegex(@"[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase)]
    private static partial Regex Email();

    [GeneratedRegex(@"(https?\s*:\s*//|www\s*\.|\bt\s*\.\s*me\b|telegram\s*\.\s*(me|org)|wa\s*\.\s*me|instagram\s*\.\s*com|facebook\s*\.\s*com|vk\s*\.\s*com|\b[a-z0-9\-]{2,}\s*\.\s*(com|uz|ru|me|org|net|io|app|link|ly|su|kz)\b)", RegexOptions.IgnoreCase)]
    private static partial Regex Link();

    [GeneratedRegex(@"(?<![\w.])@\s?[A-Za-z][A-Za-z0-9_.]{2,31}")]
    private static partial Regex Username();

    // Uzbek is agglutinative ("telegramga", "telegramdan"), so messenger names match as prefixes.
    [GeneratedRegex(@"\b(telegram\w*|телеграм\w*|whats\s*app\w*|вотсап\w*|ватсап\w*|instagram\w*|insta\b|инстаграм\w*|инста\b|viber\w*|вайбер\w*|imo\b|tg\s*da\b)", RegexOptions.IgnoreCase)]
    private static partial Regex Messenger();

    [GeneratedRegex(@"(?<!\d)(8600|9860|5614|6262)(?!\d)")]
    private static partial Regex CardPrefix();

    [GeneratedRegex(@"\+\s*9\s*9\s*8|(?<!\d)998[\s\-().]*\d{2}")]
    private static partial Regex UzPhonePrefix();

    /// <summary>Digits possibly separated by spaces, dashes, dots or brackets ("90 123-45-67", "(90) 1234567").</summary>
    [GeneratedRegex(@"\d(?:[\s\-().]{0,2}\d)+")]
    private static partial Regex DigitRun();

    [GeneratedRegex(@"^(so'm|so‘m|som|sum|сум|uzs|ming|mln|млн|тыс|usd|\$)", RegexOptions.IgnoreCase)]
    private static partial Regex CurrencyWord();

    [GeneratedRegex(@"^\d{1,3}([\s.,]\d{3})+$")]
    private static partial Regex ThousandsGrouped();

    [GeneratedRegex(@"[\p{L}']+|\d+")]
    private static partial Regex WordToken();
}
