using Northgate.Api.Errors;
using Northgate.Api.Persistence;
using Northgate.BuildingBlocks.Calendar;
using Northgate.Quoting.Domain;

namespace Northgate.Api.Quotes;

/// <summary>
/// POST /api/quotes: validates every field, then prices and saves the quote (FR-001..FR-012).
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
        QuoteRequestValidator validator,
        BusinessCalendar calendar,
        NorthgateDbContext db,
        CancellationToken cancellationToken)
    {
        // One reading of the clock per request: validation and creation share one business day.
        var now = calendar.Now;
        var validation = validator.Validate(new QuoteRequest(
            request.BusinessName, request.BusinessType, request.InsuredValue, request.StartDate), now);
        if (validation.Value is not { } valid)
        {
            return ProblemResults.Validation(validation.Errors);
        }

        var quote = Quote.Create(valid.BusinessName, valid.BusinessType, valid.InsuredValue, valid.StartDate, calendar, now);
        db.Quotes.Add(quote);
        await db.SaveChangesAsync(cancellationToken);

        // No GET by reference in R01 (finding quotes is R02), so no Location header.
        return TypedResults.Created((string?)null, QuoteDto.From(quote));
    }
}
