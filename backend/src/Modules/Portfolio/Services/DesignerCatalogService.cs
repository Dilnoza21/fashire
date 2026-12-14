using Fashire.Modules.AiAssistant;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Portfolio.Services;

public sealed record DesignerCardDto(Guid Id, string FullName, string Specialization, string City, bool IsPro, bool IsPromoted,
    int CompletedOrdersCount, int SkillScore, decimal Rating, int RatingCount, int VerifiedWorksCount, IReadOnlyList<string> TopTags,
    string? CoverImageUrl);

public sealed record DesignerPublicProfileDto(Guid Id, string FullName, string Specialization, string City, string Bio, bool IsPro,
    bool IsPromoted, int CompletedOrdersCount, int SkillScore, decimal Rating, int RatingCount, IReadOnlyList<SkillDto> Skills,
    IReadOnlyList<PortfolioItemDto> Portfolio, StyleSummaryDto Style);

/// <summary>
/// Designer style summary aggregated from every analysed portfolio work (verified works weigh 2×):
/// most frequent style keywords, garment types, techniques and work types.
/// </summary>
public sealed record StyleSummaryDto(IReadOnlyList<string> TopStyleKeywords, IReadOnlyList<string> TopGarmentTypes,
    IReadOnlyList<string> TopTechniques, IReadOnlyList<string> TopWorkTypes, int AnalyzedWorks, int VerifiedWorks);

/// <summary>Skill rating derived from portfolio tags: verified works weigh 3×, self-uploaded works 1×.</summary>
public sealed record SkillDto(string Tag, int Score, int VerifiedCount);

public sealed record UpdateDesignerProfileRequest(string? FullName, string? Specialization, string? City, string? Bio);

public sealed class DesignerCatalogService(DbContext db)
{
    public async Task<List<DesignerCardDto>> GetCatalogAsync(string? search, string? city, string? tag, int page, int pageSize, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var q = db.Set<DesignerProfile>().AsNoTracking().Include(p => p.User).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = $"%{search.Trim()}%";
            q = q.Where(p => EF.Functions.ILike(p.User.FullName, s) || EF.Functions.ILike(p.Specialization, s) || EF.Functions.ILike(p.Bio, s));
        }
        if (!string.IsNullOrWhiteSpace(city)) q = q.Where(p => EF.Functions.ILike(p.City, city.Trim()));

        var profiles = await q
            .OrderByDescending(p => p.IsPromoted && (p.PromotedUntil == null || p.PromotedUntil > now))
            .ThenByDescending(p => p.IsPro && (p.ProExpiresAt == null || p.ProExpiresAt > now))
            .ThenByDescending(p => p.SkillScore)
            .ThenByDescending(p => p.Rating)
            .ThenByDescending(p => p.CompletedOrdersCount)
            .ToListAsync(ct);

        var ids = profiles.Select(p => p.UserId).ToList();
        var items = await db.Set<PortfolioItem>().AsNoTracking().Where(i => ids.Contains(i.DesignerId)).ToListAsync(ct);
        var byDesigner = items.GroupBy(i => i.DesignerId).ToDictionary(g => g.Key, g => g.ToList());

        var cards = profiles.Select(p =>
        {
            var works = byDesigner.GetValueOrDefault(p.UserId) ?? [];
            return new DesignerCardDto(p.UserId, p.User.FullName, p.Specialization, p.City, p.IsProActive(now), p.IsPromotedActive(now),
                p.CompletedOrdersCount, p.SkillScore, p.Rating, p.RatingCount, works.Count(w => w.IsVerifiedWork),
                BuildSkills(works).Take(4).Select(s => s.Tag).ToList(),
                works.OrderByDescending(w => w.IsVerifiedWork).ThenByDescending(w => w.CreatedAt).FirstOrDefault()?.ImageUrl);
        });
        if (!string.IsNullOrWhiteSpace(tag))
        {
            var t = tag.StartsWith('#') ? tag : "#" + tag;
            cards = cards.Where(c => c.TopTags.Contains(t, StringComparer.OrdinalIgnoreCase));
        }
        return cards.Skip(Math.Max(0, page - 1) * pageSize).Take(pageSize).ToList();
    }

    public async Task<Result<DesignerPublicProfileDto>> GetProfileAsync(Guid designerId, CancellationToken ct)
    {
        var p = await db.Set<DesignerProfile>().AsNoTracking().Include(x => x.User).FirstOrDefaultAsync(x => x.UserId == designerId, ct);
        if (p is null) return Error.NotFound("Dizayner");
        var works = await db.Set<PortfolioItem>().AsNoTracking().Where(i => i.DesignerId == designerId)
            .OrderByDescending(i => i.IsVerifiedWork).ThenByDescending(i => i.CreatedAt).ToListAsync(ct);
        var now = DateTime.UtcNow;
        return new DesignerPublicProfileDto(p.UserId, p.User.FullName, p.Specialization, p.City, p.Bio, p.IsProActive(now), p.IsPromotedActive(now),
            p.CompletedOrdersCount, p.SkillScore, p.Rating, p.RatingCount, BuildSkills(works), works.Select(PortfolioService.ToDto).ToList(),
            BuildStyleSummary(works));
    }

    public async Task<Result> UpdateMyProfileAsync(Guid designerId, UpdateDesignerProfileRequest req, CancellationToken ct)
    {
        var p = await db.Set<DesignerProfile>().Include(x => x.User).FirstOrDefaultAsync(x => x.UserId == designerId, ct);
        if (p is null) return Error.Forbidden("Faqat dizaynerlar uchun");
        if (!string.IsNullOrWhiteSpace(req.FullName)) p.User.FullName = req.FullName.Trim();
        if (req.Specialization is not null) p.Specialization = req.Specialization.Trim();
        if (req.City is not null) p.City = req.City.Trim();
        if (req.Bio is not null) p.Bio = req.Bio.Trim();
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public const int VerifiedStyleWeight = 2;

    public static StyleSummaryDto BuildStyleSummary(IEnumerable<PortfolioItem> works)
    {
        var styled = works.Select(w => (Style: w.GetStyle(), w.IsVerifiedWork)).Where(x => x.Style is not null).ToList();

        List<string> Top(Func<StyleProfile, IEnumerable<string?>> pick, int take) =>
            styled.SelectMany(x => pick(x.Style!).Where(v => !string.IsNullOrWhiteSpace(v))
                    .Select(v => (Value: v!.Trim().ToLowerInvariant(), Weight: x.IsVerifiedWork ? VerifiedStyleWeight : 1)))
                .GroupBy(v => v.Value)
                .Select(g => (g.Key, Weight: g.Sum(v => v.Weight)))
                .OrderByDescending(g => g.Weight).ThenBy(g => g.Key)
                .Take(take).Select(g => g.Key).ToList();

        return new StyleSummaryDto(
            Top(s => s.StyleKeywords, 6),
            Top(s => [s.GarmentType], 4),
            Top(s => s.Techniques, 6),
            Top(s => [s.WorkType], 3),
            styled.Count, styled.Count(x => x.IsVerifiedWork));
    }

    public static List<SkillDto> BuildSkills(IEnumerable<PortfolioItem> works) =>
        works.SelectMany(w => w.AiTags.Select(t => (Tag: t, w.IsVerifiedWork)))
            .GroupBy(x => x.Tag)
            .Select(g => new SkillDto(g.Key, g.Sum(x => x.IsVerifiedWork ? 3 : 1), g.Count(x => x.IsVerifiedWork)))
            .OrderByDescending(s => s.Score).ThenBy(s => s.Tag).ToList();
}
