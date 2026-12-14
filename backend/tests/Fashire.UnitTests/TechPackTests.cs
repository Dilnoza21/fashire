using Fashire.Modules.AiAssistant;

namespace Fashire.UnitTests;

public class TechPackFallbackTests
{
    private const string DemoText =
        "Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan.";

    [Fact]
    public async Task Demo_order_text_becomes_a_fashion_tech_pack()
    {
        var tz = await new KeywordAiAssistant().GenerateTzAsync(DemoText);
        var tp = tz.TechPack!;
        Assert.Equal("ayollar paltosi", tp.GarmentType);
        Assert.Equal("ayollar", tp.TargetGroup);
        Assert.Equal("oversize", tp.Silhouette);
        Assert.Equal("42–52", tp.SizeRange);
        Assert.Equal(50, tp.Quantity);
        Assert.Equal(["lekala", "gradatsiya", "texnologik-karta"], tp.RequiredWork);
        Assert.Equal("Murakkab", tp.Complexity);
        Assert.True(tp.EstimatedPriceUzsMin > 0 && tp.EstimatedPriceUzsMax > tp.EstimatedPriceUzsMin);
        Assert.Contains("Mato tanlanmagan", tp.MissingInfo);
        Assert.Contains(tp.MissingInfo, m => m.Contains("jadval"));
        Assert.Contains("#ustki-kiyim", tz.Tags);
        Assert.Contains("#lekala", tz.Tags);
    }

    [Fact]
    public void Nothing_is_invented_for_a_vague_request()
    {
        var tp = KeywordAiAssistant.BuildTechPack("bizga chiroyli narsa kerak");
        Assert.Null(tp.GarmentType);
        Assert.Null(tp.TargetGroup);
        Assert.Null(tp.Silhouette);
        Assert.Null(tp.SizeRange);
        Assert.Null(tp.Quantity);
        Assert.Empty(tp.Fabrics);
        Assert.Contains("Kiyim turi aniq ko'rsatilmagan", tp.MissingInfo);
        Assert.Contains("Partiya hajmi (necha dona) ko'rsatilmagan", tp.MissingInfo);
    }

    [Theory]
    [InlineData("kelinlik ko'ylagi, fatin va atlas, kashta bilan", "kelinlik ko'ylagi", "ayollar")]
    [InlineData("o'g'il bolalar uchun maktab formasi, 120 dona", "maktab formasi", "bolalar")]
    [InlineData("erkaklar klassik kostyumi, 48-56", "erkaklar kostyumi", "erkaklar")]
    [InlineData("ayollar sport kostyumi, trikotaj", "ayollar sport kiyimi", "ayollar")]
    public void Garment_and_target_are_detected(string text, string garment, string target)
    {
        var tp = KeywordAiAssistant.BuildTechPack(text);
        Assert.Equal(garment, tp.GarmentType);
        Assert.Equal(target, tp.TargetGroup);
    }

    [Fact]
    public void Fabrics_get_purpose_and_composition()
    {
        var tp = KeywordAiAssistant.BuildTechPack("palto: 80% jun mato, astar va dublerin bilan, yoqa latskan, cho'ntaklar");
        Assert.Contains(tp.Fabrics, f => f.Name == "jun mato" && f.Purpose == "asosiy mato" && f.Composition == "80% jun mato");
        Assert.Contains(tp.Fabrics, f => f.Purpose == "astar");
        Assert.Contains(tp.Fabrics, f => f.Purpose == "dublerin");
        Assert.Contains("cho'ntaklar", tp.ConstructionDetails);
    }

    [Fact]
    public void Short_keywords_only_match_at_word_start()
    {
        Assert.False(FashionVocabulary.Has("bu ishimiz yengil", "shim"));
        Assert.True(FashionVocabulary.Has("klassik shimlar", "shim"));
        Assert.Equal("palto", FashionVocabulary.GarmentKey("Ayollar kuzgi paltosi"));
    }

    [Fact]
    public void Price_estimate_scales_with_complexity()
    {
        var simple = FashionVocabulary.EstimatePrice(["lekala"], "Oddiy")!.Value;
        var hard = FashionVocabulary.EstimatePrice(["lekala"], "Murakkab")!.Value;
        Assert.True(hard.Min > simple.Min && hard.Max > simple.Max);
        Assert.Null(FashionVocabulary.EstimatePrice([], "Oddiy"));
    }
}
