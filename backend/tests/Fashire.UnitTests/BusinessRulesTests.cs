using Fashire.Modules.AiAssistant;
using Fashire.Modules.Billing.Commission;
using Fashire.Modules.Contracts.Domain;
using Fashire.Modules.Identity.Domain;

namespace Fashire.UnitTests;

public class CommissionTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Standard_designer_pays_10_percent()
    {
        var r = CommissionCalculator.Default.Calculate(1_500_000m, new DesignerProfile(), Now);
        Assert.Equal(10m, r.Percent);
        Assert.Equal(150_000m, r.Commission);
        Assert.Equal(1_350_000m, r.DesignerNet);
    }

    [Fact]
    public void Pro_designer_pays_5_percent()
    {
        var pro = new DesignerProfile { IsPro = true, ProExpiresAt = Now.AddDays(10) };
        var r = CommissionCalculator.Default.Calculate(1_500_000m, pro, Now);
        Assert.Equal(5m, r.Percent);
        Assert.Equal(75_000m, r.Commission);
        Assert.Equal(1_425_000m, r.DesignerNet);
    }

    [Fact]
    public void Expired_pro_falls_back_to_standard()
    {
        var expired = new DesignerProfile { IsPro = true, ProExpiresAt = Now.AddMinutes(-1) };
        Assert.Equal(10m, CommissionCalculator.Default.Calculate(100_000m, expired, Now).Percent);
    }

    [Fact]
    public void Commission_plus_net_equals_total()
    {
        var r = CommissionCalculator.Calculate(333_333m, 0.05m);
        Assert.Equal(333_333m, r.Commission + r.DesignerNet);
    }
}

public class EscrowStateMachineTests
{
    [Theory]
    [InlineData(ContractStatus.AwaitingFunding, ContractStatus.Funded, true)]
    [InlineData(ContractStatus.AwaitingFunding, ContractStatus.Approved, false)]
    [InlineData(ContractStatus.Funded, ContractStatus.Submitted, true)]
    [InlineData(ContractStatus.Funded, ContractStatus.Approved, false)]
    [InlineData(ContractStatus.Submitted, ContractStatus.Approved, true)]
    [InlineData(ContractStatus.Submitted, ContractStatus.Disputed, true)]
    [InlineData(ContractStatus.Disputed, ContractStatus.Refunded, true)]
    [InlineData(ContractStatus.Disputed, ContractStatus.Approved, true)]
    [InlineData(ContractStatus.Approved, ContractStatus.Refunded, false)]
    [InlineData(ContractStatus.Refunded, ContractStatus.Funded, false)]
    public void Transition_table(ContractStatus from, ContractStatus to, bool allowed) =>
        Assert.Equal(allowed, EscrowStateMachine.CanTransition(from, to));

    [Fact]
    public void Happy_path_sets_timestamps_and_auto_release()
    {
        var now = DateTime.UtcNow;
        var c = new Contract { TotalAmount = 1_000_000m };
        Assert.True(c.Fund(now).IsSuccess);
        Assert.True(c.Submit("o.png", "o.png", "image/png", now).IsSuccess);
        Assert.True(c.SetPreviewReady("o.png", "p.jpg", "http://x/p.jpg", now));
        Assert.Equal(now.AddDays(5), c.AutoReleaseAt);
        Assert.True(c.Approve(10m, 100_000m, 900_000m, now).IsSuccess);
        Assert.Equal(ContractStatus.Approved, c.Status);
        Assert.Null(c.AutoReleaseAt);
        Assert.True(c.Fund(now).IsFailure);
    }
}

public class DesignerProfileTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Free_plan_is_limited_to_5_proposals_per_month()
    {
        var p = new DesignerProfile();
        for (var i = 0; i < 5; i++) { Assert.True(p.CanSendProposal(Now)); p.RegisterProposal(Now); }
        Assert.False(p.CanSendProposal(Now));
        Assert.Equal(0, p.RemainingProposals(Now));
        Assert.True(p.CanSendProposal(Now.AddMonths(1)), "counter resets in a new month");
    }

    [Fact]
    public void Pro_has_unlimited_proposals()
    {
        var p = new DesignerProfile();
        p.ActivatePro(Now);
        for (var i = 0; i < 20; i++) p.RegisterProposal(Now);
        Assert.True(p.CanSendProposal(Now));
        Assert.Null(p.RemainingProposals(Now));
        Assert.Equal(Now.AddDays(30), p.ProExpiresAt);
    }

    [Fact]
    public void Renewing_pro_extends_from_current_expiry()
    {
        var p = new DesignerProfile();
        p.ActivatePro(Now);
        p.ActivatePro(Now.AddDays(1));
        Assert.Equal(Now.AddDays(60), p.ProExpiresAt);
    }

    [Fact]
    public void Third_violation_mutes_chat_for_24h()
    {
        var u = new User();
        Assert.False(u.RegisterViolation(Now));
        Assert.False(u.RegisterViolation(Now));
        Assert.True(u.RegisterViolation(Now));
        Assert.Equal(Now.AddHours(24), u.IsChatMutedUntil);
        Assert.True(u.IsMuted(Now.AddHours(23)));
        Assert.False(u.IsMuted(Now.AddHours(25)));
    }
}

public class KeywordAiTests
{
    [Fact]
    public async Task Builds_structured_tz_from_free_text()
    {
        var tz = await new KeywordAiAssistant().GenerateTzAsync(
            "Ayollar ko'ylagi uchun lekala kerak, S dan XL gacha gradatsiya. 7 kunda, byudjet 1.5 mln so'm");
        Assert.Equal(1_500_000m, tz.SuggestedBudgetUzs);
        Assert.Equal(7, tz.SuggestedDeadlineDays);
        Assert.Contains("#lekala", tz.Tags);
        Assert.Contains("#ayollar", tz.Tags);
        Assert.NotEmpty(tz.Deliverables);
    }

    [Fact]
    public async Task Tags_images_from_title()
    {
        var r = await new KeywordAiAssistant().TagImageAsync([], "image/png", "CLO3D palto renderi", null);
        Assert.Contains("#3d", r.Tags);
        Assert.Contains("#ustki-kiyim", r.Tags);
    }
}
