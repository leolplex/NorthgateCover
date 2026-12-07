using System.Globalization;
using Northgate.Quoting.Contracts;

namespace Northgate.Quoting.Domain;

/// <summary>The rules a review and the reviewed quote must meet (008:FR-003, EC-002, EC-003).</summary>
public static class ReviewRules
{
    private const string QuoteReferenceField = "quoteReference";

    /// <summary>
    /// The decision, trimmed name and reason, or every field error: decision APPROVE or DECLINE
    /// (REVIEW_DECISION_INVALID), the agent-name rules on reviewerName, and for a decline a
    /// reason of 1 to 500 characters (REVIEW_REASON_REQUIRED). An approval keeps no reason.
    /// </summary>
    public static (ValidReview? Review, IReadOnlyList<QuoteError> Errors) Check(string? decision, string? reviewerName, string? reason)
    {
        var errors = new List<QuoteError>();
        ReviewDecision? parsed = decision?.Trim() switch
        {
            "APPROVE" => ReviewDecision.Approved,
            "DECLINE" => ReviewDecision.Declined,
            _ => null,
        };
        if (parsed is null)
        {
            errors.Add(new QuoteError(QuoteErrorCode.ReviewDecisionInvalid, "decision", QuoteErrorCode.Messages.ReviewDecisionInvalid));
        }

        var name = reviewerName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors.Add(new QuoteError(QuoteErrorCode.AgentNameRequired, "reviewerName", QuoteErrorCode.Messages.AgentNameRequired));
        }
        else if (name.Length > QuoteReview.ReviewerNameMaxLength)
        {
            var message = QuoteErrorCode.Messages.AgentNameTooLong
                .Replace("{agentNameMaxLength}", QuoteReview.ReviewerNameMaxLength.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            errors.Add(new QuoteError(QuoteErrorCode.AgentNameTooLong, "reviewerName", message));
        }

        var why = reason?.Trim();
        if (parsed == ReviewDecision.Declined && (string.IsNullOrEmpty(why) || why.Length > QuoteReview.ReasonMaxLength))
        {
            errors.Add(new QuoteError(QuoteErrorCode.ReviewReasonRequired, "reason", QuoteErrorCode.Messages.ReviewReasonRequired));
        }

        return errors.Count > 0
            ? (null, errors)
            : (new ValidReview(parsed!.Value, name!, parsed == ReviewDecision.Declined ? why : null), []);
    }

    /// <summary>
    /// The rule <paramref name="quote"/> breaks for a review on <paramref name="today"/>:
    /// expired (QUOTE_EXPIRED), does not need review (QUOTE_REVIEW_NOT_NEEDED), or null.
    /// An existing review is the use case's check (409).
    /// </summary>
    public static QuoteError? CheckQuote(Quote quote, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(quote);
        var reference = quote.Reference ?? throw new InvalidOperationException("Only a saved quote can be reviewed.");
        if (today > quote.ValidUntil)
        {
            var message = QuoteErrorCode.Messages.QuoteExpired
                .Replace("{quoteReference}", reference, StringComparison.Ordinal)
                .Replace("{validUntil}", quote.ValidUntil.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), StringComparison.Ordinal);
            return new QuoteError(QuoteErrorCode.QuoteExpired, QuoteReferenceField, message);
        }
        if (quote.ReviewRequirement is null)
        {
            var message = QuoteErrorCode.Messages.QuoteReviewNotNeeded.Replace("{quoteReference}", reference, StringComparison.Ordinal);
            return new QuoteError(QuoteErrorCode.QuoteReviewNotNeeded, QuoteReferenceField, message);
        }
        return null;
    }

    /// <summary>QUOTE_ALREADY_REVIEWED for the quote (008:US2-AS4, EC-001).</summary>
    public static QuoteError AlreadyReviewed(string quoteReference) => new(
        QuoteErrorCode.QuoteAlreadyReviewed,
        QuoteReferenceField,
        QuoteErrorCode.Messages.QuoteAlreadyReviewed.Replace("{quoteReference}", quoteReference, StringComparison.Ordinal));
}
