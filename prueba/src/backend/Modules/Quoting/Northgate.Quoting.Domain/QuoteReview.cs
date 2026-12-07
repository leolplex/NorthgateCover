using Northgate.BuildingBlocks.Calendar;
using Northgate.Quoting.Contracts;

namespace Northgate.Quoting.Domain;

/// <summary>
/// A reviewer's decision on a quote that needs review: who, when and why (008:FR-003). At most
/// one per quote, and it never changes (append-only, constitution Principle IV).
/// </summary>
public sealed class QuoteReview
{
    /// <summary>Longest reviewer name after trimming: the agent-name rule (003 FR-010).</summary>
    public static readonly int ReviewerNameMaxLength = 100;

    /// <summary>Longest decline reason after trimming (008:EC-003).</summary>
    public static readonly int ReasonMaxLength = 500;

    // For the persistence layer only; values are set through Create.
    private QuoteReview()
    {
        ReviewerName = string.Empty;
    }

    public int Id { get; private set; }
    public int QuoteId { get; private set; }
    public ReviewDecision Decision { get; private set; }
    public string ReviewerName { get; private set; }

    /// <summary>Why the quote was declined; null for an approval.</summary>
    public string? Reason { get; private set; }

    public DateTimeOffset ReviewedAt { get; private set; }
    public DateOnly ReviewedOn { get; private set; }

    /// <summary>
    /// A review of a saved quote, made at <paramref name="reviewedAt"/>, from values that
    /// passed the field rules (ReviewRules.Check).
    /// </summary>
    public static QuoteReview Create(Quote quote, ValidReview review, BusinessCalendar calendar, DateTimeOffset reviewedAt)
    {
        ArgumentNullException.ThrowIfNull(quote);
        ArgumentNullException.ThrowIfNull(review);
        ArgumentNullException.ThrowIfNull(calendar);
        if (quote.Id == 0) { throw new InvalidOperationException("Only a saved quote can be reviewed."); }

        return new QuoteReview
        {
            QuoteId = quote.Id,
            Decision = review.Decision,
            ReviewerName = review.ReviewerName,
            Reason = review.Reason,
            ReviewedAt = reviewedAt,
            ReviewedOn = calendar.BusinessDateOf(reviewedAt),
        };
    }
}

/// <summary>A review that passed every field rule: name and reason trimmed.</summary>
public sealed record ValidReview(ReviewDecision Decision, string ReviewerName, string? Reason);
