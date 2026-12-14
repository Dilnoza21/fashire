using Fashire.Modules.Portfolio.Imaging;
using Fashire.Modules.AiAssistant;
using Fashire.Modules.Identity.Domain;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Shared.Jobs;
using Fashire.Modules.Portfolio.Jobs;
using Fashire.Shared.Results;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;

namespace Fashire.Modules.Portfolio.Services;

public sealed record PortfolioItemDto(Guid Id, Guid DesignerId, string Title, string Description, string ImageUrl,
    IReadOnlyList<string> AiTags, string AiStatus, bool IsVerifiedWork, Guid? SourceContractId, DateTime CreatedAt, StyleProfile? Style);

public sealed record UploadFile(Stream Content, string FileName, string ContentType, long Length);

public sealed class PortfolioService(DbContext db, IFileStorage storage, IJobScheduler jobs)
{
    public const long MaxImageBytes = 10 * 1024 * 1024;
    private static readonly string[] AllowedTypes = ["image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif"];

    public async Task<Result<PortfolioItemDto>> UploadAsync(Guid designerId, UploadFile file, string title, string? description, CancellationToken ct)
    {
        if (!await db.Set<DesignerProfile>().AnyAsync(p => p.UserId == designerId, ct)) return Error.Forbidden("Faqat dizaynerlar uchun");
        if (string.IsNullOrWhiteSpace(title)) return Error.Validation("title_required", "Sarlavha kiriting");
        if (!AllowedTypes.Contains(file.ContentType.ToLowerInvariant())) return Error.Validation("invalid_file", "Faqat rasm: JPG, PNG, WEBP, GIF");
        if (file.Length is <= 0 or > MaxImageBytes) return Error.Validation("file_too_large", "Rasm hajmi 10 MB dan oshmasin");

        using var ms = new MemoryStream();
        await file.Content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var hash = await ImageHashService.TryComputeAsync(bytes, ct);

        var item = new PortfolioItem
        {
            DesignerId = designerId, Title = title.Trim(), Description = description?.Trim() ?? "", AiStatus = AiTaggingStatus.Pending,
            PerceptualHash = hash is null ? null : ImageHashService.ToStored(hash.Value),
        };
        var ext = Path.GetExtension(file.FileName) is { Length: > 0 and <= 5 } e ? e.ToLowerInvariant() : ".jpg";
        item.ImageKey = $"portfolio/{designerId:N}/{item.Id:N}{ext}";
        await storage.UploadAsync(Buckets.PublicPreviews, item.ImageKey, new MemoryStream(bytes), file.ContentType, ct);
        item.ImageUrl = storage.GetPublicUrl(Buckets.PublicPreviews, item.ImageKey);

        db.Add(item);
        await db.SaveChangesAsync(ct);
        // Vision AI tagging runs in the background; the designer gets a "PortfolioItemUpdated" SignalR event when it is done.
        jobs.Enqueue<PortfolioAiTaggingJob>(j => j.RunAsync(item.Id, file.ContentType.ToLowerInvariant()));
        return ToDto(item);
    }

    public async Task<List<PortfolioItemDto>> GetByDesignerAsync(Guid designerId, CancellationToken ct) =>
        (await db.Set<PortfolioItem>().AsNoTracking().Where(p => p.DesignerId == designerId)
            .OrderByDescending(p => p.IsVerifiedWork).ThenByDescending(p => p.CreatedAt).ToListAsync(ct))
        .Select(ToDto).ToList();

    public async Task<Result> DeleteAsync(Guid designerId, Guid itemId, CancellationToken ct)
    {
        var item = await db.Set<PortfolioItem>().FirstOrDefaultAsync(p => p.Id == itemId, ct);
        if (item is null) return Error.NotFound("Portfolio ishi");
        if (item.DesignerId != designerId) return Error.Forbidden();
        if (item.IsVerifiedWork) return Error.Conflict("verified_locked", "Tasdiqlangan amaliy ishni o'chirib bo'lmaydi");
        db.Remove(item);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public static PortfolioItemDto ToDto(PortfolioItem p) =>
        new(p.Id, p.DesignerId, p.Title, p.Description, p.ImageUrl, p.AiTags, p.AiStatus.ToString(), p.IsVerifiedWork, p.SourceContractId, p.CreatedAt,
            p.GetStyle());
}
