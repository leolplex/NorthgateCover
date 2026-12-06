using Northgate.BuildingBlocks.Money;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Domain;

namespace Northgate.Api.Quotes;

/// <summary>A business type the form can offer (contracts/openapi.yaml BusinessTypeOption).</summary>
public sealed record BusinessTypeOptionDto(BusinessType Code, string Name, decimal RatePerThousand);

/// <summary>
/// The rating parameters the quote document shows in each breakdown line's working
/// (contracts/openapi.yaml RatingParameters, FR-002).
/// </summary>
public sealed record RatingParametersDto(decimal LargeValueThreshold, decimal LargeValueLoadingPercent, decimal MinimumPremium);

/// <summary>Values and limits the quote form needs (contracts/openapi.yaml QuoteOptions).</summary>
public sealed record QuoteOptionsDto(
    DateOnly Today,
    DateOnly StartDateMin,
    DateOnly StartDateMax,
    decimal InsuredValueMin,
    decimal InsuredValueMax,
    int BusinessNameMaxLength,
    IReadOnlyList<BusinessTypeOptionDto> BusinessTypes,
    RatingParametersDto Rating);

/// <summary>
/// Request body for POST /api/quotes. Every field is nullable so a missing value becomes a
/// coded validation error, not a binding failure (research R-10).
/// </summary>
public sealed record CreateQuoteRequestDto(string? BusinessName, string? BusinessType, decimal? InsuredValue, string? StartDate);

/// <summary>How the premium was built (contracts/openapi.yaml PremiumBreakdown).</summary>
public sealed record PremiumBreakdownDto(decimal BasePremium, decimal LargeValueLoading, decimal MinimumAdjustment, decimal AnnualPremium);

/// <summary>A saved, priced quote (contracts/openapi.yaml Quote).</summary>
public sealed record QuoteDto(
    string Reference,
    string BusinessName,
    BusinessType BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly TermEndDate,
    PremiumBreakdownDto Breakdown,
    DateOnly CreatedOn,
    DateOnly ValidUntil)
{
    // Amounts always carry 2 decimals in responses (Money in openapi.yaml): 200000 -> 200000.00.
    public static QuoteDto From(Quote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        return new QuoteDto(
            quote.Reference ?? throw new InvalidOperationException("Only a saved quote has a reference."),
            quote.BusinessName,
            quote.BusinessType,
            Money.WithCents(quote.InsuredValue),
            quote.StartDate,
            quote.TermEndDate,
            new PremiumBreakdownDto(
                Money.WithCents(quote.BasePremium),
                Money.WithCents(quote.LargeValueLoading),
                Money.WithCents(quote.MinimumAdjustment),
                Money.WithCents(quote.AnnualPremium)),
            quote.CreatedOn,
            quote.ValidUntil);
    }
}
