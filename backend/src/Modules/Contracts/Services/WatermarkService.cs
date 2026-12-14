using System.Numerics;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Fashire.Modules.Contracts.Services;

/// <summary>
/// Produces the low-quality, watermarked preview that the client sees before approving.
/// Images are downscaled (max 1200px, JPEG q=60) and covered with a diagonal "PREVIEW - PLATFORM ESCROW" grid.
/// Non-image deliverables (PDF, DXF lekala, ZIP…) get a generated placeholder card with the same watermark.
/// </summary>
public sealed class WatermarkService
{
    public const string WatermarkText = "PREVIEW - PLATFORM ESCROW";
    private const int MaxPreviewSide = 1200;
    private static readonly FontFamily? Family = ResolveFontFamily();

    /// <summary>
    /// Uploaded files are untrusted. Hardening against the open ImageSharp 3.1.x advisories (3.2+ needs a license key):
    ///  - only JPEG/PNG/WebP/GIF/BMP are decoded; TIFF is never decoded (GHSA-jjfr-hcj7-qf5w, GHSA-v76p-62qx-wwq2, GHSA-wmxv-xphr-5c9g)
    ///    and never encoded (GHSA-j9gm-c75j-xc9q);
    ///  - metadata is skipped, so embedded ICC profiles are never parsed (GHSA-gwg2-r3hj-4w44); this also strips EXIF/GPS;
    ///  - HistogramEqualization (GHSA-j3p4-wp97-rph4) is not used anywhere.
    /// Anything else becomes the placeholder card. Only the first frame is decoded.
    /// </summary>
    internal static readonly DecoderOptions SafeDecoder = new()
    {
        Configuration = new Configuration(new JpegConfigurationModule(), new PngConfigurationModule(), new WebpConfigurationModule(),
            new GifConfigurationModule(), new BmpConfigurationModule()),
        MaxFrames = 1,
        SkipMetadata = true,
    };

    public static bool IsImage(string contentType) => contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                                                       && !contentType.Contains("svg", StringComparison.OrdinalIgnoreCase);

    public async Task<MemoryStream> CreatePreviewAsync(Stream original, string contentType, string fileName, CancellationToken ct)
    {
        Image<Rgba32> image;
        if (IsImage(contentType))
        {
            try { image = await Image.LoadAsync<Rgba32>(SafeDecoder, original, ct); }
            catch (Exception e) when (e is UnknownImageFormatException or InvalidImageContentException or NotSupportedException) { image = Placeholder(fileName); }
        }
        else image = Placeholder(fileName);

        using (image)
        {
            if (image.Width > MaxPreviewSide || image.Height > MaxPreviewSide) // downscale only, never enlarge
                image.Mutate(x => x.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(MaxPreviewSide, MaxPreviewSide) }));
            ApplyWatermark(image);
            var output = new MemoryStream();
            await image.SaveAsJpegAsync(output, new JpegEncoder { Quality = 60 }, ct);
            output.Position = 0;
            return output;
        }
    }

    /// <summary>Clean, small thumbnail for the designer's public "verified work" card (created only after approval).</summary>
    public async Task<MemoryStream?> CreateThumbnailAsync(Stream original, string contentType, CancellationToken ct)
    {
        if (!IsImage(contentType)) return null;
        try
        {
            using var image = await Image.LoadAsync<Rgba32>(SafeDecoder, original, ct);
            if (image.Width > 800 || image.Height > 800)
                image.Mutate(x => x.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(800, 800) }));
            var output = new MemoryStream();
            await image.SaveAsJpegAsync(output, new JpegEncoder { Quality = 75 }, ct);
            output.Position = 0;
            return output;
        }
        catch (UnknownImageFormatException) { return null; }
    }

    private static void ApplyWatermark(Image<Rgba32> image)
    {
        var w = image.Width;
        var h = image.Height;
        var center = new PointF(w / 2f, h / 2f);
        var rotation = Matrix3x2Extensions.CreateRotationDegrees(-30, center);
        var color = Color.FromRgba(255, 255, 255, 110);
        var shadow = Color.FromRgba(0, 0, 0, 70);

        image.Mutate(ctx =>
        {
            ctx.SetDrawingTransform(rotation);
            var diagonal = (float)Math.Sqrt(w * w + h * h);
            if (Family is { } family)
            {
                var font = family.CreateFont(Math.Max(8, Math.Min(w, h) / 14f), FontStyle.Bold);
                var step = font.Size * 3.2f;
                for (var y = center.Y - diagonal; y < center.Y + diagonal; y += step)
                {
                    var opts = new RichTextOptions(font)
                    {
                        Origin = new PointF(center.X, y),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                    };
                    var line = string.Join("     ", Enumerable.Repeat(WatermarkText, 3));
                    var shadowOpts = new RichTextOptions(opts) { Origin = new PointF(center.X + 2, y + 2) };
                    ctx.DrawText(shadowOpts, line, shadow);
                    ctx.DrawText(opts, line, color);
                }
            }
            else
            {
                // No fonts on the host (e.g. slim Linux container): hatch pattern still makes the preview unusable.
                for (var y = center.Y - diagonal; y < center.Y + diagonal; y += 40)
                    ctx.DrawLine(color, 6, new PointF(center.X - diagonal, y), new PointF(center.X + diagonal, y));
            }
        });
    }

    private static Image<Rgba32> Placeholder(string fileName)
    {
        var img = new Image<Rgba32>(1200, 800, Color.ParseHex("#2b2d42"));
        if (Family is { } family)
        {
            img.Mutate(ctx =>
            {
                var title = new RichTextOptions(family.CreateFont(48, FontStyle.Bold))
                    { Origin = new PointF(600, 340), HorizontalAlignment = HorizontalAlignment.Center };
                var sub = new RichTextOptions(family.CreateFont(30))
                    { Origin = new PointF(600, 430), HorizontalAlignment = HorizontalAlignment.Center, WrappingLength = 1000 };
                ctx.DrawText(title, "Topshirilgan fayl", Color.White);
                ctx.DrawText(sub, System.IO.Path.GetFileName(fileName), Color.LightGray);
            });
        }
        return img;
    }

    private static FontFamily? ResolveFontFamily()
    {
        foreach (var name in new[] { "Arial", "Segoe UI", "DejaVu Sans", "Liberation Sans", "Helvetica", "Noto Sans" })
            if (SystemFonts.Collection.TryGet(name, out var f)) return f;
        var any = SystemFonts.Collection.Families.FirstOrDefault();
        return any == default ? null : any;
    }
}
