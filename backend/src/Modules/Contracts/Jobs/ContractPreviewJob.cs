using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Contracts.Services;
using Fashire.Modules.Portfolio.Imaging;
using Fashire.Shared.Realtime;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fashire.Modules.Contracts.Jobs;

/// <summary>
/// Hangfire job (TZ 4.3): reads the original from the private bucket, draws the diagonal "PREVIEW - PLATFORM ESCROW" watermark
/// on a low-res copy and stores it in the public bucket. Starts the 5-day auto-release clock.
/// </summary>
public sealed class ContractPreviewJob(DbContext db, IFileStorage storage, WatermarkService watermark, OriginalityChecker originality,
    IRealtimeNotifier realtime, ILogger<ContractPreviewJob> logger)
{
    public async Task RunAsync(Guid contractId, string originalKey)
    {
        var c = await db.Set<Contract>().FirstOrDefaultAsync(x => x.Id == contractId);
        if (c is null || c.OriginalDeliverableUrl != originalKey || c.PreviewStatus == PreviewStatus.Ready) return;

        try
        {
            await using var download = await storage.DownloadAsync(Buckets.PrivateDeliverables, originalKey);
            using var original = new MemoryStream();
            await download.CopyToAsync(original);
            await CheckOriginalityAsync(c, original.ToArray());
            original.Position = 0;

            await using var preview = await watermark.CreatePreviewAsync(original, c.DeliverableContentType ?? "application/octet-stream",
                c.DeliverableFileName ?? "file", CancellationToken.None);
            var previewKey = originalKey[..originalKey.LastIndexOf('/')] + "/preview.jpg";
            await storage.UploadAsync(Buckets.PublicPreviews, previewKey, preview, "image/jpeg");
            if (!c.SetPreviewReady(originalKey, previewKey, storage.GetPublicUrl(Buckets.PublicPreviews, previewKey), DateTime.UtcNow)) return;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Watermark preview failed for contract {ContractId}", contractId);
            if (!c.SetPreviewFailed(originalKey)) return;
            await db.SaveChangesAsync();
            throw; // let Hangfire retry
        }

        await db.SaveChangesAsync();
        await realtime.NotifyUsersAsync([c.ClientId, c.DesignerId], RealtimeEvents.ContractUpdated,
            new { contractId = c.Id, orderId = c.OrderId, status = c.Status.ToString(), previewStatus = c.PreviewStatus.ToString(),
                  originalityWarning = c.OriginalityWarningJson is not null });
    }

    /// <summary>Perceptual hash + "possible copy" check. Never blocks the delivery: failures are only logged.</summary>
    private async Task CheckOriginalityAsync(Contract c, byte[] original)
    {
        try
        {
            if (!WatermarkService.IsImage(c.DeliverableContentType ?? "")) return;
            var hash = await ImageHashService.TryComputeAsync(original);
            if (hash is null) return;
            c.DeliverableHash = ImageHashService.ToStored(hash.Value);
            var warning = await originality.FindSimilarAsync(c, hash.Value);
            c.OriginalityWarningJson = warning is null ? null : OriginalityChecker.Serialize(warning);
            if (warning is not null)
                logger.LogWarning("Contract {ContractId}: deliverable is {Percent}% similar to {Type} {WorkId}", c.Id, warning.SimilarityPercent,
                    warning.SimilarWorkType, warning.SimilarWorkId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Originality check failed for contract {ContractId}", c.Id);
        }
    }
}
