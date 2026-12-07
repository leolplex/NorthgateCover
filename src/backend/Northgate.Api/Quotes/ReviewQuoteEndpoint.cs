using Northgate.Api.Errors;
using Northgate.Quoting.Contracts;

namespace Northgate.Api.Quotes;

/// <summary>Request body for POST /api/quotes/{reference}/review; every field may be missing.</summary>
public sealed record ReviewQuoteRequestDto(string? Decision, string? ReviewerName, string? Reason);

/// <summary>
/// POST /api/quotes/{reference}/review: the Quoting module checks and saves the review
/// (008:FR-003); this endpoint maps the result to HTTP.
/// </summary>
public static class ReviewQuoteEndpoint
{
    public static IEndpointRouteBuilder MapReviewQuote(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/quotes/{reference}/review", Handle)
            .WithName("reviewQuote")
            .Produces<QuoteDto>()
            .Produces<ProblemBody>(StatusCodes.Status400BadRequest, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status404NotFound, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status409Conflict, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status422UnprocessableEntity, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(
        string reference,
        ReviewQuoteRequestDto request,
        IQuotingModule quoting,
        CancellationToken cancellationToken)
    {
        var result = await quoting.ReviewQuoteAsync(
            new ReviewQuote(reference, request.Decision, request.ReviewerName, request.Reason),
            cancellationToken);
        return result.Quote is { } quote
            ? TypedResults.Ok(QuoteDto.From(quote))
            : ProblemResults.ForReview(result.Failure!.Value, result.Errors);
    }
}
