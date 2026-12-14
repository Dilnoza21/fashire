using Fashire.Modules.Identity.Domain;

namespace Fashire.Modules.Billing.Commission;

public sealed record CommissionBreakdown(decimal Percent, decimal Commission, decimal DesignerNet);

/// <summary>Strategy pattern: platform commission charged to the designer when escrow is released.</summary>
public interface ICommissionStrategy
{
    string Name { get; }
    decimal Rate { get; }
    bool AppliesTo(DesignerProfile designer, DateTime now);
}

public sealed class ProCommission : ICommissionStrategy
{
    public string Name => "PRO";
    public decimal Rate => 0.05m;
    public bool AppliesTo(DesignerProfile designer, DateTime now) => designer.IsProActive(now);
}

public sealed class StandardCommission : ICommissionStrategy
{
    public string Name => "Standard";
    public decimal Rate => 0.10m;
    public bool AppliesTo(DesignerProfile designer, DateTime now) => true;
}

public sealed class CommissionCalculator(IEnumerable<ICommissionStrategy> strategies)
{
    // Most specific (lowest rate) first, Standard is the catch-all.
    private readonly ICommissionStrategy[] _ordered = strategies.OrderBy(s => s.Rate).ToArray();

    public static CommissionCalculator Default { get; } = new([new ProCommission(), new StandardCommission()]);

    public ICommissionStrategy Pick(DesignerProfile designer, DateTime now) => _ordered.First(s => s.AppliesTo(designer, now));

    public CommissionBreakdown Calculate(decimal total, DesignerProfile designer, DateTime now) => Calculate(total, Pick(designer, now).Rate);

    /// <summary>Commission = Total × Rate (rounded to whole so'm), DesignerNet = Total − Commission.</summary>
    public static CommissionBreakdown Calculate(decimal total, decimal rate)
    {
        var commission = Math.Round(total * rate, 0, MidpointRounding.AwayFromZero);
        return new CommissionBreakdown(rate * 100m, commission, total - commission);
    }
}
