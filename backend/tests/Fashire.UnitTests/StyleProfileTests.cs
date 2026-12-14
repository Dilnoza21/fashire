using Fashire.Modules.AiAssistant;
using Fashire.Modules.Portfolio.Domain;
using Fashire.Modules.Portfolio.Services;

namespace Fashire.UnitTests;

public class StyleProfileTests
{
    private static PortfolioItem Work(bool verified, string work, string? garment, string[] keywords, string[] techniques)
    {
        var item = new PortfolioItem { IsVerifiedWork = verified };
        item.SetStyle(new StyleProfile(work, garment, null, keywords, techniques));
        return item;
    }

    [Fact]
    public void Verified_works_weigh_twice_in_the_style_summary()
    {
        var works = new[]
        {
            Work(false, "eskiz", "ayollar ko'ylagi", ["romantik"], ["drapirovka"]),
            Work(false, "eskiz", "ayollar ko'ylagi", ["romantik"], ["drapirovka"]),
            Work(true, "lekala", "ayollar paltosi", ["minimalizm"], ["gradatsiya"]),
            Work(true, "lekala", "ayollar paltosi", ["minimalizm"], ["gradatsiya"]),
            Work(true, "lekala", "ayollar paltosi", ["klassik"], ["gradatsiya"]),
            new PortfolioItem(), // not analysed yet → ignored
        };
        var s = DesignerCatalogService.BuildStyleSummary(works);
        Assert.Equal("ayollar paltosi", s.TopGarmentTypes[0]);   // 3 verified × 2 = 6 > 2
        Assert.Equal("minimalizm", s.TopStyleKeywords[0]);       // 2 × 2 = 4 > romantik 2
        Assert.Equal("gradatsiya", s.TopTechniques[0]);
        Assert.Equal("lekala", s.TopWorkTypes[0]);
        Assert.Equal((5, 3), (s.AnalyzedWorks, s.VerifiedWorks));
    }

    [Fact]
    public void Keyword_style_inference_reads_work_type_garment_and_techniques()
    {
        var style = KeywordAiAssistant.InferStyle("Ayollar oversize paltosi lekalasi, 42-52 gradatsiya", ["#lekala", "#ustki-kiyim", "#ayollar"]);
        Assert.Equal("lekala", style.WorkType);
        Assert.Equal("ayollar paltosi", style.GarmentType);
        Assert.Equal("oversize", style.Silhouette);
        Assert.Contains("gradatsiya", style.Techniques);
        Assert.Contains("tashqi kiyim estetikasi", style.StyleKeywords);
    }

    [Fact]
    public async Task Fallback_image_tagging_returns_a_style_profile()
    {
        var r = await new KeywordAiAssistant().TagImageAsync([], "image/png", "Atlas naqshli kelinlik ko'ylagi eskizi", "kashta bilan");
        Assert.NotNull(r.Style);
        Assert.Equal("kelinlik ko'ylagi", r.Style!.GarmentType);
        Assert.Contains("milliy naqsh", r.Style.StyleKeywords);
        Assert.Contains("kashtachilik", r.Style.Techniques);
    }
}
