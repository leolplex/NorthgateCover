using Northgate.Api.Errors;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Quotes;

/// <summary>
/// GET /api/quotes/{reference}: the Policy module answers with the quote and its issue status
/// (003 FR-015, research P-03); this endpoint maps it to HTTP.
/// </summary>
public static class QuoteToIssueEndpoint
{
    public static IEndpointRouteBuilder MapQuoteToIssue(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/quotes/{reference}", Handle)
            .WithName("getQuoteToIssue")
            .Produces<QuoteToIssueDto>()
            .Produces<ProblemBody>(StatusCodes.Status404NotFound, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(string reference, IPolicyModule policies, CancellationToken cancellationToken)
    {
        var result = await policies.FindQuoteToIssueAsync(reference, cancellationToken);
        return result.Quote is { } found
            ? TypedResults.Ok(QuoteToIssueDto.From(found))
            : ProblemResults.QuoteNotFound();
    }
}
