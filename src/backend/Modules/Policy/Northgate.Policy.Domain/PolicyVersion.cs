using Northgate.BuildingBlocks.Rating;

namespace Northgate.Policy.Domain;

/// <summary>The cover from a date (003 FR-008). Version 1 is created at issue; never changed.</summary>
public sealed class PolicyVersion
{
    // For the persistence layer only.
    private PolicyVersion()
    {
    }

    internal PolicyVersion(int number, DateOnly effectiveDate, decimal insuredValue, PremiumBreakdown breakdown)
    {
        Number = number;
        EffectiveDate = effectiveDate;
        InsuredValue = insuredValue;
        BasePremium = breakdown.BasePremium;
        LargeValueLoading = breakdown.LargeValueLoading;
        MinimumAdjustment = breakdown.MinimumAdjustment;
        AnnualPremium = breakdown.AnnualPremium;
    }

    public int Id { get; private set; }
    public int Number { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public decimal InsuredValue { get; private set; }
    public decimal BasePremium { get; private set; }
    public decimal LargeValueLoading { get; private set; }
    public decimal MinimumAdjustment { get; private set; }
    public decimal AnnualPremium { get; private set; }

    public PremiumBreakdown Breakdown => new(BasePremium, LargeValueLoading, MinimumAdjustment, AnnualPremium);
}
