namespace Fashire.Shared.Storage;

public static class Buckets
{
    public const string PublicPreviews = "public-previews";
    public const string PrivateDeliverables = "private-deliverables";
}

public interface IFileStorage
{
    /// <summary>Uploads an object and returns its key.</summary>
    Task<string> UploadAsync(string bucket, string key, Stream content, string contentType, CancellationToken ct = default);

    /// <summary>Direct (unsigned) URL; only meaningful for the public bucket.</summary>
    string GetPublicUrl(string bucket, string key);

    /// <summary>Time-limited presigned GET URL (used for private deliverables).</summary>
    Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default);

    Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default);
}
