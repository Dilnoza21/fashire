using Fashire.Modules.Contracts.Services;
using Fashire.Modules.Portfolio.Imaging;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Fashire.UnitTests;

public class ImageHashTests
{
    /// <summary>A "design": gradient background with garment-like blocks, deterministic per seed.</summary>
    private static Image<Rgba32> Design(int seed, int width = 800, int height = 600)
    {
        var rnd = new Random(seed);
        var img = new Image<Rgba32>(width, height);
        img.Mutate(x =>
        {
            x.Fill(new LinearGradientBrush(new PointF(0, 0), new PointF(width, height), GradientRepetitionMode.None,
                new ColorStop(0, Color.FromRgb((byte)rnd.Next(256), (byte)rnd.Next(256), (byte)rnd.Next(256))),
                new ColorStop(1, Color.FromRgb((byte)rnd.Next(256), (byte)rnd.Next(256), (byte)rnd.Next(256)))));
            for (var i = 0; i < 6; i++)
                x.Fill(Color.FromRgb((byte)rnd.Next(256), (byte)rnd.Next(256), (byte)rnd.Next(256)),
                    new RectangleF(rnd.Next(width - 200), rnd.Next(height - 200), 60 + rnd.Next(180), 60 + rnd.Next(180)));
        });
        return img;
    }

    private static async Task<byte[]> Png(Image img)
    {
        using var ms = new MemoryStream();
        await img.SaveAsPngAsync(ms);
        return ms.ToArray();
    }

    [Fact]
    public async Task Same_image_has_distance_zero()
    {
        using var a = Design(1);
        var bytes = await Png(a);
        Assert.Equal(0, ImageHashService.Distance((await ImageHashService.TryComputeAsync(bytes))!.Value, ImageHashService.Compute(a)));
    }

    [Fact]
    public void Resized_and_recompressed_copy_is_close()
    {
        using var a = Design(2);
        using var b = a.Clone(x => x.Resize(331, 248));
        Assert.InRange(ImageHashService.Distance(ImageHashService.Compute(a), ImageHashService.Compute(b)), 0, 4);
    }

    [Fact]
    public async Task Watermarked_preview_is_still_recognised_as_the_same_work()
    {
        using var a = Design(3);
        await using var preview = await new WatermarkService().CreatePreviewAsync(new MemoryStream(await Png(a)), "image/png", "a.png", default);
        var watermarked = (await ImageHashService.TryComputeAsync(preview))!.Value;
        Assert.InRange(ImageHashService.Distance(ImageHashService.Compute(a), watermarked), 0, ImageHashService.SimilarityThreshold);
    }

    [Theory]
    [InlineData(4, 5)]
    [InlineData(6, 7)]
    [InlineData(8, 9)]
    public void Different_designs_are_far_apart(int s1, int s2)
    {
        using var a = Design(s1);
        using var b = Design(s2);
        Assert.True(ImageHashService.Distance(ImageHashService.Compute(a), ImageHashService.Compute(b)) > 20);
    }

    [Fact]
    public async Task Flat_images_get_no_hash_so_blank_pages_never_match_each_other()
    {
        using var red = new Image<Rgba32>(300, 200, Color.Red);
        using var blue = new Image<Rgba32>(300, 200, Color.Blue);
        Assert.Null(await ImageHashService.TryComputeAsync(await Png(red)));
        Assert.Null(ImageHashService.ComputeComparable(blue));
        using var design = Design(10);
        Assert.NotNull(ImageHashService.ComputeComparable(design));
    }

    [Fact]
    public async Task Non_images_have_no_hash_and_storage_round_trips()
    {
        Assert.Null(await ImageHashService.TryComputeAsync("%PDF-1.7 lekala"u8.ToArray()));
        const ulong h = 0xF0F0_0000_FFFF_1234;
        Assert.Equal(h, ImageHashService.FromStored(ImageHashService.ToStored(h)));
        Assert.Equal(100, ImageHashService.SimilarityPercent(0));
        Assert.Equal(84, ImageHashService.SimilarityPercent(10));
    }
}
