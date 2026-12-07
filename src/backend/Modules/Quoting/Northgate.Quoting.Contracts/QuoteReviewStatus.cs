namespace Northgate.Quoting.Contracts;

/// <summary>A reviewer's decision on a quote that needs review (008:FR-003).</summary>
public enum ReviewDecision
{
    Approved,
    Declined,
}

/// <summary>
/// Whether a quote needs review and why (the threshold when it was created), and once it is
/// reviewed, who decided what, on which business day and why (008:FR-002, FR-003).
/// </summary>
public sealed record QuoteReviewStatus(
    bool Needed,
    decimal? Threshold,
    ReviewDecision? Decision,
    string? ReviewerName,
    DateOnly? ReviewedOn,
    string? Reason)
{
    public static readonly QuoteReviewStatus NotNeeded = new(false, null, null, null, null, null);
}
