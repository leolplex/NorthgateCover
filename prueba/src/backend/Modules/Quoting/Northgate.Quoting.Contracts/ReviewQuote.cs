namespace Northgate.Quoting.Contracts;

/// <summary>
/// A review of a quote, as received (008:FR-003): decision APPROVE or DECLINE, the reviewer's
/// name and, to decline, the reason. Every field may be missing.
/// </summary>
public sealed record ReviewQuote(string? Reference, string? Decision, string? ReviewerName, string? Reason);

/// <summary>Why a review was refused; the API picks the status from it.</summary>
public enum ReviewFailure
{
    /// <summary>Invalid fields (400).</summary>
    Invalid,

    /// <summary>No quote has the reference (404).</summary>
    QuoteNotFound,

    /// <summary>The quote already has a review (409).</summary>
    AlreadyReviewed,

    /// <summary>The quote has expired or does not need review (422).</summary>
    NotReviewable,
}

/// <summary>Exactly one of: the reviewed quote, or the failure and its errors.</summary>
public sealed record ReviewQuoteResult
{
    private ReviewQuoteResult(CreatedQuote? quote, ReviewFailure? failure, IReadOnlyList<QuoteError> errors)
    {
        Quote = quote;
        Failure = failure;
        Errors = errors;
    }

    public CreatedQuote? Quote { get; }

    public ReviewFailure? Failure { get; }

    public IReadOnlyList<QuoteError> Errors { get; }

    public static ReviewQuoteResult Reviewed(CreatedQuote quote) =>
        new(quote ?? throw new ArgumentNullException(nameof(quote)), null, []);

    public static ReviewQuoteResult Refused(ReviewFailure failure, IReadOnlyList<QuoteError> errors) =>
        errors is { Count: > 0 } ? new(null, failure, errors) : throw new ArgumentException("A refusal needs at least one error.", nameof(errors));
}
