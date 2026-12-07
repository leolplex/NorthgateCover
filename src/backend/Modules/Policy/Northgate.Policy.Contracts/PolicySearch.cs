namespace Northgate.Policy.Contracts;

/// <summary>
/// A policy search (007) as the agent sent it: text, status, page and page size, all unparsed
/// so the module reports every invalid one.
/// </summary>
public sealed record PolicySearch(string? Text, string? Status, string? Page, string? PageSize);

/// <summary>One policy in a search result, as of today.</summary>
public sealed record PolicySummary(
    string PolicyNumber,
    string BusinessName,
    PolicyStatus Status,
    DateOnly StartDate,
    DateOnly TermEndDate,
    decimal PremiumInForce);

/// <summary>One page of matches, newest policy first, with the totals.</summary>
public sealed record PolicySearchPage(
    IReadOnlyList<PolicySummary> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

/// <summary>A page, or the field errors (400).</summary>
public sealed record PolicySearchResult(PolicySearchPage? Page, IReadOnlyList<PolicyError> Errors)
{
    public static PolicySearchResult Found(PolicySearchPage page) => new(page, []);

    public static PolicySearchResult Rejected(IReadOnlyList<PolicyError> errors) => new(null, errors);
}
