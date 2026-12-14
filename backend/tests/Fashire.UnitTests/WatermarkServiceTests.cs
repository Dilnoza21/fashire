using Fashire.Modules.Contracts.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Fashire.UnitTests;

public class WatermarkServiceTests
{
    private static MemoryStream Png(int w, int h)
    {
        using var img = new Image<Rgba32>(w, h, Color.Red);
        var ms = new MemoryStream();
        img.SaveAsPng(ms);
        ms.Position = 0;
        return ms;
    }

    [Fact]
    public async Task Large_images_are_downscaled_to_1200px_jpeg()
    {
        await using var preview = await new WatermarkService().CreatePreviewAsync(Png(3000, 2000), "image/png", "a.png", default);
        using var img = await Image.LoadAsync(preview);
        Assert.Equal(1200, img.Width);
        Assert.Equal(800, img.Height);
        Assert.Equal("JPEG", img.Metadata.DecodedImageFormat!.Name);
    }

    [Fact]
    public async Task Small_images_are_not_enlarged()
    {
        await using var preview = await new WatermarkService().CreatePreviewAsync(Png(300, 200), "image/png", "a.png", default);
        using var img = await Image.LoadAsync(preview);
        Assert.Equal(300, img.Width);
    }

    [Fact]
    public async Task Watermark_changes_pixels()
    {
        await using var preview = await new WatermarkService().CreatePreviewAsync(Png(600, 600), "image/png", "a.png", default);
        using var img = await Image.LoadAsync<Rgba32>(preview);
        var distinct = new HashSet<Rgba32>();
        img.ProcessPixelRows(a => { for (var y = 0; y < a.Height; y += 7) foreach (var p in a.GetRowSpan(y)) distinct.Add(p); });
        Assert.True(distinct.Count > 5, "preview should contain watermark pixels, not a flat colour");
    }

    [Fact]
    public async Task Non_image_files_get_a_placeholder_preview()
    {
        await using var preview = await new WatermarkService().CreatePreviewAsync(new MemoryStream([1, 2, 3]), "application/pdf", "lekala.pdf", default);
        using var img = await Image.LoadAsync(preview);
        Assert.Equal(1200, img.Width);
    }
}
