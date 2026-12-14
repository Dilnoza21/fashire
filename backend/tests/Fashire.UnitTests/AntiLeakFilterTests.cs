using Fashire.Modules.Chat.Services;

namespace Fashire.UnitTests;

public class AntiLeakFilterTests
{
    [Theory]
    [InlineData("Menga +998 90 123 45 67 ga qo'ng'iroq qiling", "phone")]
    [InlineData("raqamim 901234567", "phone")]
    [InlineData("90 123-45-67 ga yozing", "phone")]
    [InlineData("(90) 123 45 67", "phone")]
    [InlineData("998901234567", "phone")]
    [InlineData("Telegramdan topasiz: @dizayner_uz", "username")]
    [InlineData("@ madina_design", "username")]
    [InlineData("t.me/madina_design", "link")]
    [InlineData("t . me/abc", "link")]
    [InlineData("https://instagram.com/brand", "link")]
    [InlineData("saytim lekala.uz da", "link")]
    [InlineData("www.example.com", "link")]
    [InlineData("pochta: madina@gmail.com", "email")]
    [InlineData("8600 1234 5678 9012 kartaga tashlang", "card")]
    [InlineData("9860123456789012", "card")]
    [InlineData("kartam 8600 bilan boshlanadi", "card")]
    [InlineData("to'qson bir bir ikki uch to'rt besh olti yetti", "spelled_phone")]
    [InlineData("девять ноль один два три четыре пять", "spelled_phone")]
    [InlineData("telegramga yozing", "messenger")]
    [InlineData("WhatsApp orqali gaplashamiz", "messenger")]
    public void Blocks_contact_leaks(string text, string expectedRule)
    {
        var result = AntiLeakFilter.Check(text);
        Assert.True(result.IsBlocked, $"Expected '{text}' to be blocked");
        Assert.Equal(expectedRule, result.Rule);
    }

    [Theory]
    [InlineData("Assalomu alaykum! Lekala 7 kunda tayyor bo'ladi.")]
    [InlineData("Narxi 1 500 000 so'm bo'ladi")]
    [InlineData("Byudjet 2.000.000 atrofida")]
    [InlineData("1500000 сум устраивает")]
    [InlineData("S, M, L, XL o'lchamlarda 3 ta model")]
    [InlineData("Eskizni ertaga soat 14:30 da yuboraman")]
    [InlineData("Bir-ikki kunda javob beraman")]
    [InlineData("Mato tarkibi: 95% paxta, 5% elastan")]
    [InlineData("")]
    public void Allows_normal_messages(string text)
    {
        var result = AntiLeakFilter.Check(text);
        Assert.False(result.IsBlocked, $"'{text}' was blocked by rule {result.Rule}");
    }

    [Fact]
    public void Runs_well_under_50ms()
    {
        var text = string.Concat(Enumerable.Repeat("Salom, lekala va eskiz bo'yicha savolim bor. ", 40));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 100; i++) AntiLeakFilter.Check(text);
        Assert.True(sw.Elapsed.TotalMilliseconds / 100 < 50);
    }
}
