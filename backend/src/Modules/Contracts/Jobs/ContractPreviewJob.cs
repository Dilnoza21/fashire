using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Contracts.Services;
using Fashire.Shared.Realtime;
using Fashire.Shared.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fashire.Modules.Contracts.Jobs;

/// <summary>
/// Hangfire job (TZ 4.3): reads the original from the private bucket, draws the diagonal "PREVIEW - PLATFORM ESCROW" watermark
/// on a low-res copy and stores it in the public bucket. Starts the 5-day auto-release clock.
/// </summary>
public sealed class ContractPreviewJob(DbContext db, IFileStorage storage, WatermarkService watermark, IRealtimeNotifier realtime,
    ILogger<ContractPreviewJob> logger)
{
    public async Task RunAsync(Guid contractId, string originalKey)
    {
        var c = await db.Set<Contract>().FirstOrDefaultAsync(x => x.Id == contractId);
        if (c is null || c.OriginalDeliverableUrl != originalKey || c.PreviewStatus == PreviewStatus.Ready) return;

        try
        {
            await using var original = await storage.DownloadAsync(Buckets.PrivateDeliverables, originalKey);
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
            new { contractId = c.Id, orderId = c.OrderId, status = c.Status.ToString(), previewStatus = c.PreviewStatus.ToString() });
    }
}
