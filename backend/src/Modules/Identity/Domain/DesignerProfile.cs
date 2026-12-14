using Fashire.Shared.Payments;

namespace Fashire.Modules.Identity.Domain;

public class DesignerProfile
{
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;

    public string Specialization { get; set; } = "";
    public string City { get; set; } = "";
    public string Bio { get; set; } = "";

    public bool IsPro { get; set; }
    public DateTime? ProExpiresAt { get; set; }
    public bool IsPromoted { get; set; }
    public DateTime? PromotedUntil { get; set; }

    public int MonthlyProposalsUsed { get; set; }
    /// <summary>Month the counter belongs to (yyyy-MM, UTC). Counter resets lazily when the month changes.</summary>
    public string ProposalsPeriod { get; set; } = "";

    public int CompletedOrdersCount { get; set; }
    /// <summary>Skill score: grows with every verified (platform-completed) work.</summary>
    public int SkillScore { get; set; }
    public decimal AvailableBalance { get; set; }
    /// <summary>Average client rating (1–5) over RatingCount reviews.</summary>
    public decimal Rating { get; set; }
    public int RatingCount { get; set; }

    public void AddRating(int stars)
    {
        Rating = Math.Round((Rating * RatingCount + stars) / (RatingCount + 1), 2);
        RatingCount++;
    }

    public bool IsProActive(DateTime now) => IsPro && (ProExpiresAt is null || ProExpiresAt > now);
    public bool IsPromotedActive(DateTime now) => IsPromoted && (PromotedUntil is null || PromotedUntil > now);

    public void ActivatePro(DateTime now)
    {
        var from = IsProActive(now) && ProExpiresAt > now ? ProExpiresAt!.Value : now;
        IsPro = true;
        ProExpiresAt = from.AddDays(Prices.ProDurationDays);
    }

    public void Promote(DateTime now, int days = Prices.BoostDurationDays)
    {
        var from = IsPromotedActive(now) && PromotedUntil > now ? PromotedUntil!.Value : now;
        IsPromoted = true;
        PromotedUntil = from.AddDays(days);
    }

    public static string PeriodOf(DateTime now) => now.ToString("yyyy-MM");

    public int ProposalsUsedThisMonth(DateTime now) => ProposalsPeriod == PeriodOf(now) ? MonthlyProposalsUsed : 0;

    public int? RemainingProposals(DateTime now) =>
        IsProActive(now) ? null : Math.Max(0, Prices.FreeMonthlyProposals - ProposalsUsedThisMonth(now));

    public bool CanSendProposal(DateTime now) => RemainingProposals(now) is null or > 0;

    public void RegisterProposal(DateTime now)
    {
        var period = PeriodOf(now);
        if (ProposalsPeriod != period) { ProposalsPeriod = period; MonthlyProposalsUsed = 0; }
        MonthlyProposalsUsed++;
    }

    /// <summary>Applies expirations (called by the hourly maintenance job).</summary>
    public void ExpireFlags(DateTime now)
    {
        if (IsPro && ProExpiresAt is { } p && p <= now) IsPro = false;
        if (IsPromoted && PromotedUntil is { } u && u <= now) IsPromoted = false;
    }
}
