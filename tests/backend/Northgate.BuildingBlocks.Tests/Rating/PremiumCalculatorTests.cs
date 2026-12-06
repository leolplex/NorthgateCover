using Northgate.BuildingBlocks.Rating;

namespace Northgate.BuildingBlocks.Tests.Rating;

public class PremiumCalculatorTests
{
    [Theory]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "FR-003")]
    [Trait("Spec", "SC-001")]
    [MemberData(nameof(ReferenceCases.AllIds), MemberType = typeof(ReferenceCases))]
    public void FR002_FR003_reference_case_gives_every_line_to_the_cent(string rcId)
    {
        var expected = ReferenceCases.Get(rcId);

        var breakdown = PremiumCalculator.Calculate(expected.Type, expected.InsuredValue);

        Assert.Equal(expected.BasePremium, breakdown.BasePremium);
        Assert.Equal(expected.LargeValueLoading, breakdown.LargeValueLoading);
        Assert.Equal(expected.MinimumAdjustment, breakdown.MinimumAdjustment);
        Assert.Equal(expected.AnnualPremium, breakdown.AnnualPremium);
    }

    [Fact]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "RC-02")]
    public void FR002_the_published_loading_percent_is_the_factor_exactly_with_no_rounding()
    {
        Assert.Equal(10m, PremiumCalculator.LargeValueLoadingPercent);
        // The published percent must reproduce the factor the premium uses, to the last digit.
        Assert.Equal(PremiumCalculator.LargeValueLoadingFactor, 1m + (PremiumCalculator.LargeValueLoadingPercent / 100m));
    }

    [Theory]
    [Trait("Spec", "FR-003")]
    [MemberData(nameof(ReferenceCases.AllIds), MemberType = typeof(ReferenceCases))]
    public void FR003_breakdown_lines_add_up_to_the_annual_premium(string rcId)
    {
        var rc = ReferenceCases.Get(rcId);

        var b = PremiumCalculator.Calculate(rc.Type, rc.InsuredValue);

        Assert.Equal(b.AnnualPremium, b.BasePremium + b.LargeValueLoading + b.MinimumAdjustment);
    }

    [Fact]
    [Trait("Spec", "EC-004")]
    [Trait("Spec", "RC-05")]
    [Trait("Spec", "RC-06")]
    public void EC004_loading_applies_only_strictly_above_500000()
    {
        Assert.Equal(0.00m, PremiumCalculator.Calculate(BusinessType.Workshop, 500_000.00m).LargeValueLoading);
        Assert.Equal(225.00m, PremiumCalculator.Calculate(BusinessType.Workshop, 500_000.01m).LargeValueLoading);
    }

    [Fact]
    [Trait("Spec", "EC-005")]
    [Trait("Spec", "RC-03")]
    [Trait("Spec", "RC-04")]
    [Trait("Spec", "RC-08")]
    public void EC005_premium_below_150_becomes_150_and_exactly_150_stays()
    {
        var below = PremiumCalculator.Calculate(BusinessType.Office, 100_000.00m);
        var exactly = PremiumCalculator.Calculate(BusinessType.Office, 125_000.00m);

        Assert.Equal(150.00m, below.AnnualPremium);
        Assert.Equal(30.00m, below.MinimumAdjustment);
        Assert.Equal(150.00m, exactly.AnnualPremium);
        Assert.Equal(0.00m, exactly.MinimumAdjustment);
    }

    [Fact]
    [Trait("Spec", "EC-006")]
    [Trait("Spec", "RC-09")]
    [Trait("Spec", "RC-10")]
    [Trait("Spec", "RC-11")]
    public void EC006_rounds_once_half_to_even()
    {
        Assert.Equal(419.75m, PremiumCalculator.Calculate(BusinessType.Restaurant, 123_456.78m).AnnualPremium);
        Assert.Equal(240.50m, PremiumCalculator.Calculate(BusinessType.Office, 200_412.50m).AnnualPremium);
        Assert.Equal(150.04m, PremiumCalculator.Calculate(BusinessType.Office, 125_037.50m).AnnualPremium);
    }

    [Fact]
    [Trait("Spec", "FR-003")]
    public void FR003_lines_still_add_up_when_rounding_each_line_separately_would_not()
    {
        // research R-04: exact base 1,000.005 and loading 100.0005 round to 1,000.00 + 100.00,
        // but the total 1,100.0055 rounds to 1,100.01. Office: 833,337.50 / 1000 x 1.20.
        var b = PremiumCalculator.Calculate(BusinessType.Office, 833_337.50m);

        Assert.Equal(1_100.01m, b.AnnualPremium);
        Assert.Equal(1_000.00m, b.BasePremium);
        Assert.Equal(100.01m, b.LargeValueLoading);
        Assert.Equal(b.AnnualPremium, b.BasePremium + b.LargeValueLoading + b.MinimumAdjustment);
    }
}
