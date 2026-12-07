using Northgate.Quoting.Contracts;

namespace Northgate.Policy.Contracts;

/// <summary>A quote's issue status (003 FR-015, data-model.md "Quote status").</summary>
public enum QuoteIssueStatus
{
    Valid,
    Expired,
    Issued,
}

/// <summary>
/// A saved quote as created, with its issue status: the policy number when issued, and the
/// error an issue attempt would get now, or null (research P-03).
/// </summary>
public sealed record QuoteToIssue(CreatedQuote Quote, QuoteIssueStatus Status, string? PolicyNumber, PolicyError? BlockedBy);

/// <summary>The quote found, or null when no quote has the reference.</summary>
public sealed record QuoteToIssueResult(QuoteToIssue? Quote);
