using Fashire.Modules.AiAssistant;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Modules.Portfolio.Services;
using Fashire.Shared.Realtime;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fashire.Modules.Portfolio.Jobs;

/// <summary>Hangfire job: Vision AI tags + description for an uploaded portfolio image.</summary>
public sealed class PortfolioAiTaggingJob(DbContext db, IFileStorage storage, IAiAssistant ai, IRealtimeNotifier realtime,
    ILogger<PortfolioAiTaggingJob> logger)
{
    public async Task RunAsync(Guid itemId, string contentType)
    {
        var item = await db.Set<PortfolioItem>().FirstOrDefaultAsync(p => p.Id == itemId);
        if (item is null || item.AiStatus == AiTaggingStatus.Done || item.ImageKey is null) return;

        try
        {
            await using var image = await storage.DownloadAsync(Buckets.PublicPreviews, item.ImageKey);
            using var ms = new MemoryStream();
            await image.CopyToAsync(ms);

            var tags = await ai.TagImageAsync(ms.ToArray(), contentType, item.Title, item.Description);
            item.AiTags = tags.Tags.ToList();
            item.AiSource = tags.Source;
            item.SetStyle(tags.Style ?? KeywordAiAssistant.InferStyle($"{item.Title} {item.Description}", item.AiTags));
            if (string.IsNullOrWhiteSpace(item.Description)) item.Description = tags.Description;
            item.AiStatus = AiTaggingStatus.Done;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "AI tagging failed for portfolio item {ItemId}", itemId);
            item.AiStatus = AiTaggingStatus.Failed;
        }

        await db.SaveChangesAsync();
        await realtime.NotifyUsersAsync([item.DesignerId], RealtimeEvents.PortfolioItemUpdated, PortfolioService.ToDto(item));
    }
}
