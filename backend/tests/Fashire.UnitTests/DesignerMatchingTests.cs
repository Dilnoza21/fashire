using Fashire.Modules.AiAssistant;
using Fashire.Modules.Jobs.Matching;

namespace Fashire.UnitTests;

public class DesignerMatchScorerTests
{
    // "Ayollar uchun kuzgi palto, oversize, 42–52, 50 dona. Lekala va gradatsiya, texnologik karta."
    private static readonly MatchRequirement CoatOrder =
        new(["lekala", "gradatsiya", "texnologik-karta"], ["#lekala", "#ayollar", "#ustki-kiyim"], "palto");

    private static DesignerFacts Designer(params DesignerWork[] works) => new(Guid.NewGuid(), works, "", 0, 0, 0, false);
    private static DesignerWork W(bool verified, string? garment, params string[] tags) => new(tags, verified, garment);

    [Fact]
    public void Outerwear_pattern_maker_beats_a_dress_sketch_artist()
    {
        var outerwear = DesignerMatchScorer.Score(CoatOrder, Designer(
            W(true, "palto", "#lekala", "#ayollar", "#ustki-kiyim"),
            W(true, "palto", "#techpack", "#ustki-kiyim"),
            W(false, "kurtka", "#lekala", "#ustki-kiyim")));
        var sketcher = DesignerMatchScorer.Score(CoatOrder, Designer(
            W(false, "ko'ylak", "#eskiz", "#ayollar"),
            W(false, "kelinlik", "#eskiz", "#kelinlik")));

        Assert.True(outerwear.Score > sketcher.Score * 3);
        Assert.Equal(["lekala", "gradatsiya", "texnologik-karta", "#ayollar", "#ustki-kiyim", "palto"], outerwear.MatchedSkills);
        Assert.Equal((3, 2, 2), (outerwear.RelevantWorks, outerwear.VerifiedRelevantWorks, outerwear.GarmentWorks));
        Assert.InRange(outerwear.MatchScore, 60, 99);
    }

    [Fact]
    public void Verified_work_scores_higher_than_the_same_self_uploaded_work()
    {
        var verified = DesignerMatchScorer.Score(CoatOrder, Designer(W(true, "palto", "#lekala", "#ustki-kiyim")));
        var self = DesignerMatchScorer.Score(CoatOrder, Designer(W(false, "palto", "#lekala", "#ustki-kiyim")));
        Assert.True(verified.Score > self.Score);
    }

    [Fact]
    public void Popularity_alone_does_not_win_without_relevant_work()
    {
        var popular = new DesignerFacts(Guid.NewGuid(), [W(true, "futbolka", "#sport", "#print")], "Sport kiyim dizayneri", 50, 5m, 40, true);
        Assert.Equal(0, DesignerMatchScorer.Score(CoatOrder, popular).Score);
    }

    [Fact]
    public void Bonuses_only_break_ties()
    {
        var works = new[] { W(false, "palto", "#lekala", "#ustki-kiyim") };
        var plain = DesignerMatchScorer.Score(CoatOrder, new DesignerFacts(Guid.NewGuid(), works, "", 0, 0, 0, false));
        var rated = DesignerMatchScorer.Score(CoatOrder, new DesignerFacts(Guid.NewGuid(), works, "", 10, 5m, 12, true));
        Assert.True(rated.Score > plain.Score);
        Assert.True(rated.Score - plain.Score < DesignerMatchScorer.WorkHit, "bonuses are smaller than one required-work hit");
    }

    [Fact]
    public void Garment_in_specialization_counts_when_portfolio_lacks_it()
    {
        var spec = new DesignerFacts(Guid.NewGuid(), [W(false, null, "#lekala")], "Palto va kurtka konstruktori", 0, 0, 0, false);
        var none = new DesignerFacts(Guid.NewGuid(), [W(false, null, "#lekala")], "Konstruktor", 0, 0, 0, false);
        Assert.Equal(DesignerMatchScorer.SpecializationGarment, DesignerMatchScorer.Score(CoatOrder, spec).Score - DesignerMatchScorer.Score(CoatOrder, none).Score);
    }

    [Fact]
    public async Task Fallback_ranking_keeps_prefilter_order_and_explains_in_uzbek()
    {
        var tz = await new KeywordAiAssistant().GenerateTzAsync(
            "Ayollar uchun kuzgi palto, oversize siluet, 42–52 o'lchamlar, 50 dona partiya. Lekala va gradatsiya kerak, texnologik karta bilan.");
        DesignerCandidate C(string name, double score, int garmentWorks) => new(Guid.NewGuid(), name, "", false, score, (int)score,
            ["lekala", "gradatsiya"], ["minimalizm"], ["ayollar paltosi"], ["gradatsiya"], 4, 2, garmentWorks, 3, 4.8m, 5, []);
        var ranked = await new KeywordAiAssistant().RankDesignersAsync(tz, [C("B", 40, 0), C("A", 80, 3), C("D", 10, 0), C("C", 30, 1)]);

        Assert.Equal(3, ranked.Count);
        Assert.Equal([80, 40, 30], ranked.Select(r => r.MatchScore));
        Assert.Contains("3 ta \"ayollar paltosi\"", ranked[0].Reason);
        Assert.Contains("2 tasi platformada tasdiqlangan", ranked[0].Reason);
        Assert.EndsWith("siz so'ragan ayollar paltosi uchun mos tajriba.", ranked[0].Reason);
    }
}
