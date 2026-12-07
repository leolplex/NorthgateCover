using Northgate.BuildingBlocks.Rating;

namespace Northgate.Quoting.Contracts;

/// <summary>A business type the form can offer, with its rate.</summary>
public sealed record BusinessTypeOption(BusinessType Code, string Name, decimal RatePerThousand);

/// <summary>The rating parameters shown in each breakdown line's working.</summary>
public sealed record RatingParameters(decimal LargeValueThreshold, decimal LargeValueLoadingPercent, decimal MinimumPremium);

/// <summary>
/// Values and limits the quote form needs; today and the window share one clock reading.
/// Quotes at or above <see cref="ReviewThreshold"/> need review (008:FR-002).
/// </summary>
public sealed record QuoteOptions(
    DateOnly Today,
    DateOnly StartDateMin,
    DateOnly StartDateMax,
    decimal InsuredValueMin,
    decimal InsuredValueMax,
    int BusinessNameMaxLength,
    IReadOnlyList<BusinessTypeOption> BusinessTypes,
    RatingParameters Rating,
    decimal ReviewThreshold);
