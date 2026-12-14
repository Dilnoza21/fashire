using System.Numerics;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Fashire.Modules.Portfolio.Imaging;

/// <summary>
/// Perceptual "difference hash" (dHash, 64-bit): the image is reduced to 9×8 grayscale and each bit says whether a pixel is
/// brighter than its right neighbour. Resizing, re-compression and a semi-transparent watermark change only a few bits;
/// a different design changes about half of them. Used to flag deliverables that look copied from another designer.
/// </summary>
public static class ImageHashService
{
    /// <summary>Hamming distance at or below which two images are considered "the same work".</summary>
    public const int SimilarityThreshold = 10;

    public static ulong Compute(Image image)
    {
        using var small = image.CloneAs<L8>();
        small.Mutate(x => x.Resize(new ResizeOptions { Size = new Size(9, 8), Mode = ResizeMode.Stretch, Sampler = KnownResamplers.Box }));
        ulong hash = 0;
        var bit = 0;
        small.ProcessPixelRows(rows =>
        {
            for (var y = 0; y < 8; y++)
            {
                var row = rows.GetRowSpan(y);
                for (var x = 0; x < 8; x++, bit++)
                    if (row[x].PackedValue > row[x + 1].PackedValue) hash |= 1UL << bit;
            }
        });
        return hash;
    }

    /// <summary>Hash of an uploaded file, or null when it is not a decodable image (PDF, DXF, corrupt…).</summary>
    public static async Task<ulong?> TryComputeAsync(Stream content, CancellationToken ct = default)
    {
        try
        {
            using var image = await Image.LoadAsync(SafeImageDecoding.Options, content, ct);
            return Compute(image);
        }
        catch (Exception e) when (e is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            return null;
        }
    }

    public static Task<ulong?> TryComputeAsync(byte[] bytes, CancellationToken ct = default) => TryComputeAsync(new MemoryStream(bytes), ct);

    public static int Distance(ulong a, ulong b) => BitOperations.PopCount(a ^ b);

    public static int SimilarityPercent(int distance) => (int)Math.Round((64 - distance) * 100.0 / 64);

    /// <summary>PostgreSQL has no unsigned 64-bit column; the bits are stored unchanged in a bigint.</summary>
    public static long ToStored(ulong hash) => unchecked((long)hash);
    public static ulong FromStored(long stored) => unchecked((ulong)stored);
}
