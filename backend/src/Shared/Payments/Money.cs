namespace Fashire.Shared.Payments;

/// <summary>Platform price list (UZS). Kept in one place so web/mobile can read it from /api/billing/pricing.</summary>
public static class Prices
{
    public const decimal ProMonthly = 49_000m;
    public const decimal TopOrder7Days = 29_000m;
    public const decimal DesignerBoost7Days = 25_000m;
    public const int ProDurationDays = 30;
    public const int BoostDurationDays = 7;
    public const int FreeMonthlyProposals = 5;
    public const int AutoReleaseDays = 5;
}

public static class Providers
{
    public const string PaymeSandbox = "PaymeSandbox";
    public const string ClickSandbox = "ClickSandbox";
    public const string Payme = "Payme";
    public const string Click = "Click";
    public const string Internal = "Platform";
}
