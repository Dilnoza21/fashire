using System.Text.Json;
using Fashire.Modules.AiAssistant;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Modules.Portfolio.Services;
using Fashire.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Jobs.Matching;

public sealed record DesignerMatchDto(Guid DesignerId, string FullName, bool IsPro, int MatchScore, string Reason,
    IReadOnlyList<string> MatchedSkills, IReadOnlyList<string> TopWorkImageUrls, string Source);

/// <summary>
/// "Kim bu buyurtmani eng yaxshi bajaradi?" — step 1: deterministic prefilter over every designer's real portfolio
/// (required work, tags, garment, verified works, rating) → top 10; step 2: <see cref="IAiAssistant.RankDesignersAsync"/>
/// re-ranks them by style and the most relevant works → top 3 with reasons.
/// </summary>
public sealed class DesignerMatchingService(DbContext db, IAiAssistant ai)
{
    public const int CandidatePoolSize = 10;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<Result<List<DesignerMatchDto>>> GetMatchesAsync(Guid orderId, Guid viewerId, bool isAdmin, CancellationToken ct)
    {
        var order = await db.Set<Order>().AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null) return Error.NotFound("Buyurtma");
        if (!isAdmin && order.ClientId != viewerId) return Error.Forbidden();

        // Orders created before tech packs existed: derive one from the text with the deterministic parser.
        var tz = order.StructuredTzJson is null ? null : JsonSerializer.Deserialize<StructuredTz>(order.StructuredTzJson, Json);
        var techPack = tz?.TechPack ?? KeywordAiAssistant.BuildTechPack($"{order.Title}. {order.RawDescription}");
        tz = (tz ?? new StructuredTz(order.Title, "", order.RawDescription, [], [], [], order.BudgetAmount, order.DeadlineDays, order.Tags, [], "order"))
            with { TechPack = techPack };

        var requirement = new MatchRequirement(techPack.RequiredWork, order.Tags.Union(tz.Tags).Distinct().ToList(),
            FashionVocabulary.GarmentKey(techPack.GarmentType) ?? FashionVocabulary.GarmentKey(order.Title));

        var now = DateTime.UtcNow;
        var profiles = await db.Set<DesignerProfile>().AsNoTracking().Include(p => p.User).ToListAsync(ct);
        var ids = profiles.Select(p => p.UserId).ToList();
        var worksByDesigner = (await db.Set<PortfolioItem>().AsNoTracking().Where(i => ids.Contains(i.DesignerId)).ToListAsync(ct))
            .GroupBy(i => i.DesignerId).ToDictionary(g => g.Key, g => g.ToList());

        var scored = profiles.Select(p =>
            {
                var works = worksByDesigner.GetValueOrDefault(p.UserId) ?? [];
                var facts = new DesignerFacts(p.UserId,
                    works.Select(w => new DesignerWork(w.AiTags, w.IsVerifiedWork, FashionVocabulary.GarmentKey(w.GetStyle()?.GarmentType ?? w.Title))).ToList(),
                    p.Specialization, p.CompletedOrdersCount, p.Rating, p.RatingCount, p.IsProActive(now));
                return (Profile: p, Works: works, Match: DesignerMatchScorer.Score(requirement, facts));
            })
            .Where(x => x.Match.Score > 0)
            .OrderByDescending(x => x.Match.Score).ThenByDescending(x => x.Profile.Rating)
            .Take(CandidatePoolSize)
            .ToList();
        if (scored.Count == 0) return new List<DesignerMatchDto>();

        var candidates = scored.Select(x =>
        {
            var style = DesignerCatalogService.BuildStyleSummary(x.Works);
            return new DesignerCandidate(x.Profile.UserId, x.Profile.User.FullName, x.Profile.Specialization, x.Profile.IsProActive(now),
                x.Match.Score, x.Match.MatchScore, x.Match.MatchedSkills, style.TopStyleKeywords, style.TopGarmentTypes, style.TopTechniques,
                x.Match.RelevantWorks, x.Match.VerifiedRelevantWorks, x.Match.GarmentWorks, x.Profile.CompletedOrdersCount,
                x.Profile.Rating, x.Profile.RatingCount,
                MostRelevant(x.Works, requirement).Take(3)
                    .Select(w => $"{w.Title} — {string.Join(" ", w.AiTags)}{(w.IsVerifiedWork ? " — platformada tasdiqlangan" : "")}").ToList());
        }).ToList();

        var ranking = await ai.RankDesignersAsync(tz, candidates, ct);
        var byId = scored.ToDictionary(x => x.Profile.UserId);
        return ranking.Where(r => byId.ContainsKey(r.DesignerId)).Select(r =>
        {
            var x = byId[r.DesignerId];
            return new DesignerMatchDto(r.DesignerId, x.Profile.User.FullName, x.Profile.IsProActive(now), r.MatchScore, r.Reason,
                x.Match.MatchedSkills,
                MostRelevant(x.Works, requirement).Where(w => !string.IsNullOrEmpty(w.ImageUrl)).Take(3).Select(w => w.ImageUrl).ToList(),
                r.Source);
        }).ToList();
    }

    /// <summary>Works ordered by relevance to the order: same garment, overlapping tags, verified first, newest.</summary>
    private static IEnumerable<PortfolioItem> MostRelevant(IEnumerable<PortfolioItem> works, MatchRequirement r)
    {
        var tags = r.RequiredWork.SelectMany(w => FashionVocabulary.WorkTags.GetValueOrDefault(w) ?? []).Concat(r.Tags)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return works
            .OrderByDescending(w => r.GarmentKey is not null && FashionVocabulary.GarmentKey(w.GetStyle()?.GarmentType ?? w.Title) == r.GarmentKey)
            .ThenByDescending(w => w.AiTags.Count(tags.Contains))
            .ThenByDescending(w => w.IsVerifiedWork)
            .ThenByDescending(w => w.CreatedAt);
    }
}
