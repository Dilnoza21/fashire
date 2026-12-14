using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;

namespace Fashire.Modules.Portfolio.Imaging;

/// <summary>Decoder settings for every untrusted image the API reads (watermark previews, thumbnails, perceptual hashes).</summary>
public static class SafeImageDecoding
{
    /// <summary>
    /// Uploaded files are untrusted. Hardening against the open ImageSharp 3.1.x advisories (3.2+ needs a license key):
    ///  - only JPEG/PNG/WebP/GIF/BMP are decoded; TIFF is never decoded (GHSA-jjfr-hcj7-qf5w, GHSA-v76p-62qx-wwq2, GHSA-wmxv-xphr-5c9g)
    ///    and never encoded (GHSA-j9gm-c75j-xc9q);
    ///  - metadata is skipped, so embedded ICC profiles are never parsed (GHSA-gwg2-r3hj-4w44); this also strips EXIF/GPS;
    ///  - HistogramEqualization (GHSA-j3p4-wp97-rph4) is not used anywhere.
    /// Anything else becomes the placeholder card. Only the first frame is decoded.
    /// </summary>
    public static readonly DecoderOptions Options = new()
    {
        Configuration = new Configuration(new JpegConfigurationModule(), new PngConfigurationModule(), new WebpConfigurationModule(),
            new GifConfigurationModule(), new BmpConfigurationModule()),
        MaxFrames = 1,
        SkipMetadata = true,
    };
}
