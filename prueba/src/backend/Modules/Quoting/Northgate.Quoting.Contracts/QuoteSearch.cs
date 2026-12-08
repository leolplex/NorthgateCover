namespace Northgate.Quoting.Contracts;

/// <summary>
/// A quote search (011:FR-009) as the agent sent it: text, page and page size, all unparsed so
/// the module reports every invalid one.
/// </summary>
public sealed record QuoteSearch(string? Text, string? Page, string? PageSize);

/// <summary>One page of matching quotes, newest first, with the totals.</summary>
public sealed record QuoteSearchPage(
    IReadOnlyList<CreatedQuote> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages);

/// <summary>A page, or the field errors (400).</summary>
public sealed record QuoteSearchResult(QuoteSearchPage? Page, IReadOnlyList<QuoteError> Errors)
{
    public static QuoteSearchResult Found(QuoteSearchPage page) => new(page, []);

    public static QuoteSearchResult Rejected(IReadOnlyList<QuoteError> errors) => new(null, errors);
}
