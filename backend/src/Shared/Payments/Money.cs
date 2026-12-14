namespace Fashire.Shared.Payments;

/// <summary>Platform price list (UZS). Kept in one place so web/mobile can read it from /api/billing/pricing.</summary>
public static class Prices
{
    public const decimal ProMonthly = 49_000m;
    public const decimal TopOrder7Days = 29_000m;
    public const decimal DesignerBoost7Days = 25_000m;
    // The TZ allows 7- or 14-day ads but fixes only the 7-day prices; 14 days is priced at exactly 2× (assumption, adjust here).
    public const decimal TopOrder14Days = 58_000m;
    public const decimal DesignerBoost14Days = 50_000m;
    public static readonly int[] AdDurations = [7, 14];
    public const int ProDurationDays = 30;
    public const int BoostDurationDays = 7;
    public const int FreeMonthlyProposals = 5;
    public const int AutoReleaseDays = 5;

    public static decimal? TopOrder(int days) => days switch { 7 => TopOrder7Days, 14 => TopOrder14Days, _ => null };
    public static decimal? DesignerBoost(int days) => days switch { 7 => DesignerBoost7Days, 14 => DesignerBoost14Days, _ => null };
}

public static class Providers
{
    public const string PaymeSandbox = "PaymeSandbox";
    public const string ClickSandbox = "ClickSandbox";
    public const string Payme = "Payme";
    public const string Click = "Click";
    public const string Internal = "Platform";
}
