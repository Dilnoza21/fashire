using System.Net;
using System.Security.Cryptography;
using System.Text;
using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Billing.Gateways;
using Fashire.Modules.Billing.Merchant;
using Fashire.Modules.Identity.Domain;
using Fashire.Shared.Payments;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Fashire.UnitTests;

public class ClickSignatureTests
{
    private static ClickRequest Req(int action, long? prepareId) =>
        new(123456, 777, 1, "0f8fad5bd9cb469fa16570867728950e", "29000.00", action, 0, null, "2026-12-14 10:00:00", "", prepareId);

    [Fact]
    public void Prepare_signature_matches_click_spec()
    {
        var r = Req(0, null);
        var expected = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(
            "123456" + "777" + "secret" + "0f8fad5bd9cb469fa16570867728950e" + "29000.00" + "0" + "2026-12-14 10:00:00")));
        Assert.Equal(expected, ClickMerchantService.Sign(r, "secret"));
    }

    [Fact]
    public void Complete_signature_includes_merchant_prepare_id()
    {
        var r = Req(1, 42);
        var expected = Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(
            "123456" + "777" + "secret" + "0f8fad5bd9cb469fa16570867728950e" + "42" + "29000.00" + "1" + "2026-12-14 10:00:00")));
        Assert.Equal(expected, ClickMerchantService.Sign(r, "secret"));
        Assert.NotEqual(expected, ClickMerchantService.Sign(r, "other-secret"));
    }

    [Fact]
    public void Form_parsing_reads_all_fields()
    {
        var r = ClickRequest.FromForm(new Dictionary<string, string>
        {
            ["click_trans_id"] = "5", ["service_id"] = "7", ["click_paydoc_id"] = "9", ["merchant_trans_id"] = "abc",
            ["amount"] = "1000", ["action"] = "1", ["error"] = "-5017", ["sign_time"] = "t", ["sign_string"] = "s", ["merchant_prepare_id"] = "11",
        });
        Assert.Equal((5L, 7L, 1, -5017, 11L), (r.ClickTransId, r.ServiceId, r.Action, r.Error, r.MerchantPrepareId!.Value));
        Assert.Throws<KeyNotFoundException>(() => ClickRequest.FromForm(new Dictionary<string, string>()));
    }
}

public class PaymeAuthTests
{
    private static PaymeMerchantService Service(string? key) => new(null!, null!,
        Options.Create(new PaymentOptions { Payme = new PaymeOptions { MerchantId = "m", SecretKey = key } }), NullLogger<PaymeMerchantService>.Instance);

    private static string Basic(string s) => "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(s));

    [Fact]
    public void Accepts_only_paycom_with_the_merchant_key()
    {
        var svc = Service("test-key");
        Assert.True(svc.IsAuthorized(Basic("Paycom:test-key")));
        Assert.False(svc.IsAuthorized(Basic("Paycom:wrong")));
        Assert.False(svc.IsAuthorized(Basic("Other:test-key")));
        Assert.False(svc.IsAuthorized("Bearer x"));
        Assert.False(svc.IsAuthorized(null));
        Assert.False(svc.IsAuthorized("Basic not-base64!!"));
    }

    [Fact]
    public void Nothing_is_authorized_without_a_configured_key() => Assert.False(Service(null).IsAuthorized(Basic("Paycom:")));

    [Fact]
    public async Task Bad_credentials_get_json_rpc_error_32504_with_request_id()
    {
        var res = await Service("k").HandleAsync("""{"id":77,"method":"CheckTransaction","params":{"id":"x"}}""", Basic("Paycom:bad"), default);
        Assert.Equal(-32504, res["error"]!["code"]!.GetValue<int>());
        Assert.Equal(77, res["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task Malformed_json_gets_parse_error() =>
        Assert.Equal(-32700, (await Service("k").HandleAsync("{not json", Basic("Paycom:k"), default))["error"]!["code"]!.GetValue<int>());
}

public class IpAllowListTests
{
    [Theory]
    [InlineData("185.234.113.5", true)]
    [InlineData("185.234.113.255", true)]
    [InlineData("185.234.114.1", false)]
    [InlineData("10.0.0.7", true)]
    [InlineData("::ffff:185.234.113.9", true)]
    public void Matches_addresses_and_cidr_ranges(string ip, bool allowed) =>
        Assert.Equal(allowed, IpAllowList.IsAllowed(IPAddress.Parse(ip), ["185.234.113.0/24", "10.0.0.7"]));

    [Fact]
    public void Empty_list_allows_everything() => Assert.True(IpAllowList.IsAllowed(IPAddress.Loopback, []));
}

public class RatingAndAdPricingTests
{
    [Fact]
    public void Rating_is_a_running_average()
    {
        var p = new DesignerProfile();
        p.AddRating(5); p.AddRating(4); p.AddRating(3);
        Assert.Equal(3, p.RatingCount);
        Assert.Equal(4m, p.Rating);
        p.AddRating(5);
        Assert.Equal(4.25m, p.Rating);
    }

    [Fact]
    public void Ads_cost_7_or_14_days_only()
    {
        Assert.Equal(29_000m, Prices.TopOrder(7));
        Assert.Equal(58_000m, Prices.TopOrder(14));
        Assert.Equal(25_000m, Prices.DesignerBoost(7));
        Assert.Equal(50_000m, Prices.DesignerBoost(14));
        Assert.Null(Prices.TopOrder(10));
        Assert.Null(Prices.DesignerBoost(30));
    }

    [Fact]
    public void Boost_duration_extends_from_the_current_end()
    {
        var now = new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc);
        var p = new DesignerProfile();
        p.Promote(now, 14);
        Assert.Equal(now.AddDays(14), p.PromotedUntil);
        p.Promote(now, 7);
        Assert.Equal(now.AddDays(21), p.PromotedUntil);
    }
}
