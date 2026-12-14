using System.Text.Json;
using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Jobs.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Modules.Portfolio.Imaging;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Contracts.Services;

/// <summary>
/// Compares a delivered image with every image of OTHER designers on the platform (portfolio works and other contracts'
/// deliverables) by perceptual hash. The closest match within <see cref="ImageHashService.SimilarityThreshold"/> becomes
/// the contract's originality warning. 64-bit hashes are compared in memory: cheap even for tens of thousands of works.
/// </summary>
public sealed class OriginalityChecker(DbContext db)
{
    public async Task<OriginalityWarningDto?> FindSimilarAsync(Contract c, ulong hash, CancellationToken ct = default)
    {
        var portfolio = await db.Set<PortfolioItem>().AsNoTracking()
            .Where(p => p.DesignerId != c.DesignerId && p.PerceptualHash != null)
            .Select(p => new { p.Id, p.DesignerId, p.Title, p.ImageUrl, Hash = p.PerceptualHash!.Value })
            .ToListAsync(ct);
        var deliverables = await db.Set<Contract>().AsNoTracking()
            .Where(x => x.Id != c.Id && x.DesignerId != c.DesignerId && x.DeliverableHash != null)
            .Select(x => new { x.Id, x.DesignerId, x.OrderId, Hash = x.DeliverableHash!.Value })
            .ToListAsync(ct);

        var best = portfolio.Select(p => (Id: p.Id, Type: "portfolio", p.DesignerId, Title: (string?)p.Title, Url: (string?)p.ImageUrl,
                    OrderId: (Guid?)null, Distance: ImageHashService.Distance(hash, ImageHashService.FromStored(p.Hash))))
            .Concat(deliverables.Select(d => (Id: d.Id, Type: "contract", d.DesignerId, Title: (string?)null, Url: (string?)null,
                    OrderId: (Guid?)d.OrderId, Distance: ImageHashService.Distance(hash, ImageHashService.FromStored(d.Hash)))))
            .Where(x => x.Distance <= ImageHashService.SimilarityThreshold)
            .OrderBy(x => x.Distance)
            .FirstOrDefault();
        if (best.Type is null) return null;

        var title = best.Title ?? (best.OrderId is { } oid
            ? await db.Set<Order>().Where(o => o.Id == oid).Select(o => "Boshqa bitim: " + o.Title).FirstOrDefaultAsync(ct)
            : null);
        var percent = ImageHashService.SimilarityPercent(best.Distance);
        var where = best.Type == "portfolio" ? "boshqa dizaynerning portfolio ishiga" : "boshqa dizaynerning topshirilgan ishiga";
        return new OriginalityWarningDto(best.Id, best.Type, best.DesignerId, title, string.IsNullOrEmpty(best.Url) ? null : best.Url,
            percent, best.Distance,
            $"Diqqat: topshirilgan ish platformadagi {where} {percent}% o'xshash. Bu nusxa bo'lishi mumkin — qabul qilishdan oldin solishtirib ko'ring.",
            DateTime.UtcNow);
    }

    public static string Serialize(OriginalityWarningDto w) => JsonSerializer.Serialize(w, ContractService.WarningJson);
}
