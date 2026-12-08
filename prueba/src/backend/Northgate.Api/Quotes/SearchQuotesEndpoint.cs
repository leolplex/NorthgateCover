using Microsoft.AspNetCore.Mvc;
using Northgate.Api.Errors;
using Northgate.Policy.Contracts;
using Northgate.Quoting.Contracts;

namespace Northgate.Api.Quotes;

/// <summary>
/// GET /api/quotes: find cases by quote reference or business name (011:FR-009). The Policy
/// module answers, adding each quote's issue status; this endpoint maps it to HTTP.
/// </summary>
public static class SearchQuotesEndpoint
{
    public static IEndpointRouteBuilder MapSearchQuotes(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/quotes", Handle)
            .WithName("searchQuotes")
            .Produces<QuoteSearchPageDto>(StatusCodes.Status200OK)
            .Produces<ProblemBody>(StatusCodes.Status400BadRequest, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(
        [FromQuery] string? q,
        [FromQuery] string? page,
        [FromQuery] string? pageSize,
        IPolicyModule policies,
        CancellationToken cancellationToken)
    {
        var result = await policies.SearchQuotesAsync(new QuoteSearch(q, page, pageSize), cancellationToken);
        return result.Page is { } found
            ? TypedResults.Ok(QuoteSearchPageDto.From(found))
            : ProblemResults.SearchInvalid(result.Errors);
    }
}

/// <summary>One quote in a case search (011 data-model.md "Quote search item").</summary>
public sealed record QuoteSearchItemDto(
    string Reference,
    string BusinessName,
    DateOnly CreatedOn,
    decimal AnnualPremium,
    bool ReviewNeeded,
    ReviewDecision? ReviewDecision,
    QuoteIssueStatus IssueStatus,
    string? PolicyNumber);

/// <summary>A case search page: matches, newest first, and the totals, as 007's.</summary>
public sealed record QuoteSearchPageDto(
    IReadOnlyList<QuoteSearchItemDto> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages)
{
    public static QuoteSearchPageDto From(QuoteSearchItemPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new(
            page.Items.Select(item => new QuoteSearchItemDto(
                item.Reference,
                item.BusinessName,
                item.CreatedOn,
                item.AnnualPremium,
                item.ReviewNeeded,
                item.ReviewDecision,
                item.IssueStatus,
                item.PolicyNumber)).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems,
            page.TotalPages);
    }
}
