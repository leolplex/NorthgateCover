namespace Northgate.BuildingBlocks.Rating;

/// <summary>
/// The rating rules (spec Rating Rules, FR-002): base = value / 1,000 x rate; +10% strictly above
/// 500,000.00; minimum 150.00. Full precision until the single final rounding, half to even.
/// </summary>
public static class PremiumCalculator
{
    public static readonly decimal LargeValueThreshold = 500_000.00m;
    public static readonly decimal LargeValueLoadingFactor = 1.10m;
    public static readonly decimal MinimumPremium = 150.00m;

    /// <summary>
    /// The large-value loading as a percentage, for display: 1.10 -> 10. Not rounded, so the
    /// working always matches the factor the premium was calculated with.
    /// </summary>
    public static decimal LargeValueLoadingPercent => (LargeValueLoadingFactor - 1m) * 100m;

    public static PremiumBreakdown Calculate(BusinessType type, decimal insuredValue)
    {
        var exactBase = insuredValue / 1000m * RateTable.For(type).RatePerThousand;
        var exactLoaded = insuredValue > LargeValueThreshold ? exactBase * LargeValueLoadingFactor : exactBase;

        var roundedPreMinimum = RoundToCent(exactLoaded);
        var annual = Math.Max(roundedPreMinimum, MinimumPremium);

        // Display lines are derived so they add up to the annual premium (research R-04).
        var baseLine = RoundToCent(exactBase);
        var loadingLine = roundedPreMinimum - baseLine;
        var minimumLine = annual - roundedPreMinimum;

        return new PremiumBreakdown(baseLine, loadingLine, minimumLine, annual);
    }

    private static decimal RoundToCent(decimal value) =>
        Math.Round(value, 2, MidpointRounding.ToEven);
}
