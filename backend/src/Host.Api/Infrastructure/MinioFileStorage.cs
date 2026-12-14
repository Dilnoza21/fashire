using Fashire.Shared.Storage;
using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace Fashire.Host.Api.Infrastructure;

public sealed class MinioOptions
{
    public const string Section = "Minio";
    public string Endpoint { get; set; } = "localhost:9000";
    public string AccessKey { get; set; } = "minioadmin";
    public string SecretKey { get; set; } = "minioadmin123";
    public bool UseSsl { get; set; }
    /// <summary>Base URL browsers/apps use to reach MinIO (e.g. http://10.0.2.2:9000 for the Android emulator).</summary>
    public string PublicBaseUrl { get; set; } = "http://localhost:9000";
    public string Region { get; set; } = "us-east-1";
}

public sealed class MinioFileStorage(IMinioClient minio, IOptions<MinioOptions> options) : IFileStorage
{
    /// <summary>
    /// Presigned URLs are signed for a host name, so they are created with a client bound to PublicBaseUrl
    /// (e.g. localhost:9000) even when the API talks to MinIO through the Docker network (minio:9000). Signing is offline.
    /// </summary>
    private readonly IMinioClient _presigner = CreatePresigner(options.Value);

    private static IMinioClient CreatePresigner(MinioOptions o)
    {
        var uri = new Uri(o.PublicBaseUrl);
        return new MinioClient().WithEndpoint(uri.Authority).WithCredentials(o.AccessKey, o.SecretKey)
            .WithSSL(uri.Scheme == "https").WithRegion(o.Region).Build();
    }

    public async Task<string> UploadAsync(string bucket, string key, Stream content, string contentType, CancellationToken ct = default)
    {
        Stream data = content;
        if (!content.CanSeek)
        {
            var ms = new MemoryStream();
            await content.CopyToAsync(ms, ct);
            ms.Position = 0;
            data = ms;
        }
        await minio.PutObjectAsync(new PutObjectArgs()
            .WithBucket(bucket).WithObject(key).WithStreamData(data)
            .WithObjectSize(data.Length - data.Position).WithContentType(contentType), ct);
        return key;
    }

    public string GetPublicUrl(string bucket, string key) => $"{options.Value.PublicBaseUrl.TrimEnd('/')}/{bucket}/{key}";

    public Task<string> GetPresignedUrlAsync(string bucket, string key, TimeSpan expiry, CancellationToken ct = default) =>
        _presigner.PresignedGetObjectAsync(new PresignedGetObjectArgs().WithBucket(bucket).WithObject(key).WithExpiry((int)expiry.TotalSeconds));

    public async Task<Stream> DownloadAsync(string bucket, string key, CancellationToken ct = default)
    {
        var ms = new MemoryStream();
        await minio.GetObjectAsync(new GetObjectArgs().WithBucket(bucket).WithObject(key)
            .WithCallbackStream((s, token) => s.CopyToAsync(ms, token)), ct);
        ms.Position = 0;
        return ms;
    }

    /// <summary>Creates public-previews (anonymous read) and private-deliverables (private) buckets on startup.</summary>
    public async Task EnsureBucketsAsync(CancellationToken ct)
    {
        foreach (var bucket in new[] { Buckets.PublicPreviews, Buckets.PrivateDeliverables })
            if (!await minio.BucketExistsAsync(new BucketExistsArgs().WithBucket(bucket), ct))
                await minio.MakeBucketAsync(new MakeBucketArgs().WithBucket(bucket), ct);

        var policy = $$"""
        {"Version":"2012-10-17","Statement":[{"Effect":"Allow","Principal":{"AWS":["*"]},
         "Action":["s3:GetObject"],"Resource":["arn:aws:s3:::{{Buckets.PublicPreviews}}/*"]}]}
        """;
        await minio.SetPolicyAsync(new SetPolicyArgs().WithBucket(Buckets.PublicPreviews).WithPolicy(policy), ct);
    }
}
