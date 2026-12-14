using Fashire.Modules.AiAssistant;

namespace Fashire.Modules.Jobs.Matching;

/// <summary>What the order needs: required work types (tech pack), tags and the canonical garment key ("palto").</summary>
public sealed record MatchRequirement(IReadOnlyList<string> RequiredWork, IReadOnlyList<string> Tags, string? GarmentKey);

/// <summary>One portfolio work as the matcher sees it.</summary>
public sealed record DesignerWork(IReadOnlyList<string> Tags, bool IsVerified, string? GarmentKey);

public sealed record DesignerFacts(Guid DesignerId, IReadOnlyList<DesignerWork> Works, string Specialization, int CompletedOrders,
    decimal Rating, int RatingCount, bool IsPro);

/// <summary>Score (raw), MatchScore (0–99, share of the best possible score), matched skills and the counts used in reasons.</summary>
public sealed record MatchBreakdown(double Score, int MatchScore, IReadOnlyList<string> MatchedSkills, int RelevantWorks,
    int VerifiedRelevantWorks, int GarmentWorks);

/// <summary>
/// Step 1 of designer matching (deterministic, no AI): how much of the order's required work, tags and garment type
/// the designer has actually done. Verified (escrow-completed) works, rating and completed orders add smaller bonuses,
/// so proven domain experience always outweighs popularity.
/// </summary>
public static class DesignerMatchScorer
{
    public const double WorkHit = 18, WorkVerified = 7;      // per required work type (lekala, gradatsiya…)
    public const double TagHit = 5, TagVerified = 3;         // per other order tag (#ayollar, #ustki-kiyim…), max 5 tags
    public const double GarmentHit = 12, GarmentPerWork = 2; // same garment (palto ↔ palto), + per work up to 4
    public const double SpecializationGarment = 6;           // garment only mentioned in the specialization
    public const int MaxExtraTags = 5;

    public static MatchBreakdown Score(MatchRequirement r, DesignerFacts d)
    {
        double score = 0;
        var matched = new List<string>();
        var relevantTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var work in r.RequiredWork.Distinct())
        {
            if (!FashionVocabulary.WorkTags.TryGetValue(work, out var tags)) continue;
            relevantTags.UnionWith(tags);
            var hits = d.Works.Where(w => w.Tags.Any(t => tags.Contains(t, StringComparer.OrdinalIgnoreCase))).ToList();
            if (hits.Count == 0) continue;
            score += WorkHit + (hits.Any(h => h.IsVerified) ? WorkVerified : 0);
            matched.Add(work);
        }

        var workTagSet = r.RequiredWork.SelectMany(w => FashionVocabulary.WorkTags.GetValueOrDefault(w) ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var tag in ExtraTags(r, workTagSet))
        {
            relevantTags.Add(tag);
            var hits = d.Works.Where(w => w.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase)).ToList();
            if (hits.Count == 0) continue;
            score += TagHit + (hits.Any(h => h.IsVerified) ? TagVerified : 0);
            matched.Add(tag);
        }

        var garmentWorks = r.GarmentKey is null ? new List<DesignerWork>() : d.Works.Where(w => w.GarmentKey == r.GarmentKey).ToList();
        if (garmentWorks.Count > 0)
        {
            score += GarmentHit + Math.Min(garmentWorks.Count, 4) * GarmentPerWork + Math.Min(garmentWorks.Count(w => w.IsVerified), 4);
            matched.Add(r.GarmentKey!);
        }
        else if (r.GarmentKey is not null && FashionVocabulary.GarmentKey(d.Specialization) == r.GarmentKey)
        {
            score += SpecializationGarment;
        }

        var relevant = d.Works.Where(w => (r.GarmentKey is not null && w.GarmentKey == r.GarmentKey)
                                          || w.Tags.Any(relevantTags.Contains)).ToList();
        if (relevant.Count == 0) return new MatchBreakdown(0, 0, [], 0, 0, 0);

        score += Bonus(d);
        var match = (int)Math.Clamp(Math.Round(100 * score / MaxPossible(r)), 0, 99);
        return new MatchBreakdown(score, match, matched, relevant.Count, relevant.Count(w => w.IsVerified), garmentWorks.Count);
    }

    /// <summary>Small tie-breakers: verified works (max 5), rating above 3★, completed orders (max 10), PRO.</summary>
    public static double Bonus(DesignerFacts d) =>
        Math.Min(d.Works.Count(w => w.IsVerified), 5) * 1.5
        + (d.RatingCount > 0 ? Math.Max(0, (double)d.Rating - 3) * 2 : 0)
        + Math.Min(d.CompletedOrders, 10) * 0.5
        + (d.IsPro ? 2 : 0);

    public static double MaxPossible(MatchRequirement r)
    {
        var workTagSet = r.RequiredWork.SelectMany(w => FashionVocabulary.WorkTags.GetValueOrDefault(w) ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return r.RequiredWork.Distinct().Count(FashionVocabulary.WorkTags.ContainsKey) * (WorkHit + WorkVerified)
               + ExtraTags(r, workTagSet).Count() * (TagHit + TagVerified)
               + (r.GarmentKey is null ? 0 : GarmentHit + 4 * GarmentPerWork + 4)
               + 7.5 + 4 + 5 + 2;
    }

    private static IEnumerable<string> ExtraTags(MatchRequirement r, HashSet<string> workTags) =>
        r.Tags.Where(t => !workTags.Contains(t)).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxExtraTags);
}
