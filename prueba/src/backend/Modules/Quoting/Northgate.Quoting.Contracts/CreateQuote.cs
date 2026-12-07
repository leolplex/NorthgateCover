using Northgate.BuildingBlocks.Rating;

namespace Northgate.Quoting.Contracts;

/// <summary>
/// A request to quote. Every field may be missing; missing and malformed values come back as
/// coded errors, not exceptions (001 research R-10).
/// </summary>
public sealed record CreateQuote(string? BusinessName, string? BusinessType, decimal? InsuredValue, string? StartDate);

/// <summary>A saved, priced quote. Amounts carry exactly 2 decimals.</summary>
public sealed record CreatedQuote(
    string Reference,
    string BusinessName,
    BusinessType BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly TermEndDate,
    PremiumBreakdown Breakdown,
    DateOnly CreatedOn,
    DateOnly ValidUntil,
    QuoteReviewStatus Review);

/// <summary>Exactly one of: the created quote, or every violated rule (at most one per field).</summary>
public sealed record CreateQuoteResult
{
    private CreateQuoteResult(CreatedQuote? quote, IReadOnlyList<QuoteError> errors)
    {
        Quote = quote;
        Errors = errors;
    }

    public CreatedQuote? Quote { get; }

    public IReadOnlyList<QuoteError> Errors { get; }

    public static CreateQuoteResult Created(CreatedQuote quote) => new(quote ?? throw new ArgumentNullException(nameof(quote)), []);

    public static CreateQuoteResult Rejected(IReadOnlyList<QuoteError> errors) =>
        errors is { Count: > 0 } ? new(null, errors) : throw new ArgumentException("A rejection needs at least one error.", nameof(errors));
}
