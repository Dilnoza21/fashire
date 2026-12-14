using System.Text.RegularExpressions;

namespace Fashire.Modules.Identity.Services;

public static partial class PhoneNumber
{
    /// <summary>Normalizes Uzbek numbers to +998XXXXXXXXX. Accepts "+998 90 123-45-67", "998901234567", "901234567".</summary>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = "";
        if (string.IsNullOrWhiteSpace(input)) return false;
        var digits = NonDigits().Replace(input, "");
        if (digits.Length == 9) digits = "998" + digits;
        if (digits.Length != 12 || !digits.StartsWith("998")) return false;
        normalized = "+" + digits;
        return true;
    }

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}
