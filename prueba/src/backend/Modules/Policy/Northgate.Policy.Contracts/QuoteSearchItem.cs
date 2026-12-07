using Northgate.Quoting.Contracts;

namespace Northgate.Policy.Contracts;

/// <summary>
/// One quote in a case search (011:FR-009): what the results list shows, with the quote's issue
/// status and, when issued, its policy number, as <see cref="QuoteToIssue"/> gives them.
/// </summary>
public sealed record QuoteSearchItem(
    string Reference,
    string BusinessName,
    DateOnly CreatedOn,
    decimal AnnualPremium,
    bool ReviewNeeded,
    ReviewDecision? ReviewDecision,
    QuoteIssueStatus IssueStatus,
    string? PolicyNumber);

/// <summary>One page of quotes, newest first, with the totals; each quote once (011:FR-010).</summary>
public sealed record QuoteSearchItemPage(
    IReadOnlyList<QuoteSearchItem> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

/// <summary>A page, or the field errors (400).</summary>
public sealed record QuoteSearchItemResult(QuoteSearchItemPage? Page, IReadOnlyList<PolicyError> Errors)
{
    public static QuoteSearchItemResult Found(QuoteSearchItemPage page) => new(page, []);

    public static QuoteSearchItemResult Rejected(IReadOnlyList<PolicyError> errors) => new(null, errors);
}
