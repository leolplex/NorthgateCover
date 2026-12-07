namespace Northgate.BuildingBlocks.Rating;

/// <summary>
/// How an annual premium was built. Every line is to the cent and the lines add up exactly to
/// <see cref="AnnualPremium"/> (FR-003, research R-04).
/// </summary>
public sealed record PremiumBreakdown(
    decimal BasePremium,
    decimal LargeValueLoading,
    decimal MinimumAdjustment,
    decimal AnnualPremium);
