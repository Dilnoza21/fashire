using System.Text.Json;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Modules.Portfolio.Imaging;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;

namespace Fashire.Host.Api.Seed;

/// <summary>
/// Openly licensed photos for the demo portfolio (Seed/photos, mapped by work title in photos.json; sources and licences
/// in web/src/lib/image-credits.json). Works without a photo keep the generated design board.
/// </summary>
public sealed class SeedPhotos(IFileStorage storage, ILogger<SeedPhotos> logger)
{
    private static readonly string Dir = Path.Combine(AppContext.BaseDirectory, "Seed", "photos");

    private static readonly Lazy<Dictionary<string, string>> Map = new(() =>
    {
        var path = Path.Combine(Dir, "photos.json");
        return File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? []
            : [];
    });

    /// <summary>Uploads the photo for a seed work as a JPEG preview. Null when the title has no photo.</summary>
    public async Task<(string Key, string Url, long? Hash)?> UploadAsync(Guid designerId, Guid itemId, string title, CancellationToken ct)
    {
        if (!Map.Value.TryGetValue(title, out var file) || !File.Exists(Path.Combine(Dir, file))) return null;
        var bytes = await File.ReadAllBytesAsync(Path.Combine(Dir, file), ct);
        long? hash;
        using (var img = Image.Load(bytes))
            hash = ImageHashService.ComputeComparable(img) is { } h ? ImageHashService.ToStored(h) : null;
        var key = $"portfolio/{designerId:N}/{itemId:N}.jpg";
        await storage.UploadAsync(Buckets.PublicPreviews, key, new MemoryStream(bytes), "image/jpeg", ct);
        return (key, storage.GetPublicUrl(Buckets.PublicPreviews, key), hash);
    }

    /// <summary>
    /// Databases seeded before the photos existed still show generated boards: swap each seed work's PNG board for its photo.
    /// Idempotent (only seed items whose preview is still a .png are touched).
    /// </summary>
    public async Task RefreshAsync(DbContext db, CancellationToken ct)
    {
        if (Map.Value.Count == 0) return;
        var titles = Map.Value.Keys.ToList();
        var stale = await db.Set<PortfolioItem>()
            .Where(i => i.AiSource == "seed" && i.ImageKey != null && i.ImageKey.EndsWith(".png") && titles.Contains(i.Title))
            .ToListAsync(ct);
        if (stale.Count == 0) return;
        var done = 0;
        foreach (var item in stale)
        {
            try
            {
                if (await UploadAsync(item.DesignerId, item.Id, item.Title, ct) is not { } photo) continue;
                (item.ImageKey, item.ImageUrl, item.PerceptualHash) = (photo.Key, photo.Url, photo.Hash);
                done++;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Seed photo upload failed for {Title} (MinIO down?) – keeping the generated board", item.Title);
                break;
            }
        }
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Replaced {Count} generated seed boards with photos", done);
    }
}
