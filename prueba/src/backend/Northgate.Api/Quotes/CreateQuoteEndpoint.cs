using Northgate.Api.Errors;
using Northgate.Quoting.Contracts;

namespace Northgate.Api.Quotes;

/// <summary>
/// POST /api/quotes: the Quoting module validates every field, then prices and saves the quote
/// (FR-001..FR-012); this endpoint maps the result to HTTP.
/// </summary>
public static class CreateQuoteEndpoint
{
    public static IEndpointRouteBuilder MapCreateQuote(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/quotes", Handle)
            .WithName("createQuote")
            .Produces<QuoteDto>(StatusCodes.Status201Created)
            .Produces<ProblemBody>(StatusCodes.Status400BadRequest, ProblemResults.ContentType)
            .Produces<ProblemBody>(StatusCodes.Status500InternalServerError, ProblemResults.ContentType);
        return app;
    }

    private static async Task<IResult> Handle(
        CreateQuoteRequestDto request,
        IQuotingModule quoting,
        CancellationToken cancellationToken)
    {
        var result = await quoting.CreateQuoteAsync(
            new CreateQuote(request.BusinessName, request.BusinessType, request.InsuredValue, request.StartDate),
            cancellationToken);
        if (result.Quote is not { } quote)
        {
            return ProblemResults.Validation(result.Errors);
        }

        // No GET by reference in R01 (finding quotes is R02), so no Location header.
        return TypedResults.Created((string?)null, QuoteDto.From(quote));
    }
}
