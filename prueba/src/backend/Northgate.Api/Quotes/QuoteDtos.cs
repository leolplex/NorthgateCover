using Northgate.Api.Errors;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Quoting.Contracts;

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
    RatingParametersDto Rating,
    decimal ReviewThreshold);

/// <summary>
/// Request body for POST /api/quotes. Every field is nullable so a missing value becomes a
/// coded validation error, not a binding failure (research R-10).
/// </summary>
public sealed record CreateQuoteRequestDto(string? BusinessName, string? BusinessType, decimal? InsuredValue, string? StartDate);

/// <summary>How the premium was built (contracts/openapi.yaml PremiumBreakdown).</summary>
public sealed record PremiumBreakdownDto(decimal BasePremium, decimal LargeValueLoading, decimal MinimumAdjustment, decimal AnnualPremium);

/// <summary>Whether a quote needs review, and its review (008 contracts/openapi.yaml QuoteReview).</summary>
public sealed record QuoteReviewDto(
    bool Needed,
    decimal? Threshold,
    ReviewDecision? Decision,
    string? ReviewerName,
    DateOnly? ReviewedOn,
    string? Reason);

/// <summary>A saved, priced quote (contracts/openapi.yaml Quote, with 008's review).</summary>
public sealed record QuoteDto(
    string Reference,
    string BusinessName,
    BusinessType BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly TermEndDate,
    PremiumBreakdownDto Breakdown,
    DateOnly CreatedOn,
    DateOnly ValidUntil,
    QuoteReviewDto Review)
{
    // The module's amounts already carry 2 decimals (Money in openapi.yaml).
    public static QuoteDto From(CreatedQuote quote)
    {
        ArgumentNullException.ThrowIfNull(quote);
        return new QuoteDto(
            quote.Reference,
            quote.BusinessName,
            quote.BusinessType,
            quote.InsuredValue,
            quote.StartDate,
            quote.TermEndDate,
            new PremiumBreakdownDto(
                quote.Breakdown.BasePremium,
                quote.Breakdown.LargeValueLoading,
                quote.Breakdown.MinimumAdjustment,
                quote.Breakdown.AnnualPremium),
            quote.CreatedOn,
            quote.ValidUntil,
            new QuoteReviewDto(
                quote.Review.Needed,
                quote.Review.Threshold,
                quote.Review.Decision,
                quote.Review.ReviewerName,
                quote.Review.ReviewedOn,
                quote.Review.Reason));
    }
}

/// <summary>
/// A quote with its issue status (003 contracts/openapi.yaml QuoteToIssue): the policy number
/// when issued, and the error an issue attempt would get now, or null.
/// </summary>
public sealed record QuoteToIssueDto(QuoteDto Quote, QuoteIssueStatus Status, string? PolicyNumber, ProblemError? BlockedBy)
{
    public static QuoteToIssueDto From(QuoteToIssue found)
    {
        ArgumentNullException.ThrowIfNull(found);
        return new QuoteToIssueDto(
            QuoteDto.From(found.Quote),
            found.Status,
            found.PolicyNumber,
            found.BlockedBy is { } blocked ? new ProblemError(blocked.Code, blocked.Field, blocked.Message) : null);
    }
}
