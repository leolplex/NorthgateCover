using Northgate.Quoting.Contracts;

namespace Northgate.Api.Quotes;

/// <summary>
/// GET /api/quote-options: lets the frontend build the form and explain the premium without
/// hard-coding rates, rating parameters or computing "today" in the browser (FR-002, FR-004,
/// FR-005, FR-006). The values come from the Quoting module.
/// </summary>
public static class QuoteOptionsEndpoint
{
    public static IEndpointRouteBuilder MapQuoteOptions(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/quote-options", Handle)
            .WithName("getQuoteOptions")
            .Produces<QuoteOptionsDto>(StatusCodes.Status200OK);
        return app;
    }

    private static QuoteOptionsDto Handle(IQuotingModule quoting)
    {
        var options = quoting.GetQuoteOptions();
        return new QuoteOptionsDto(
            options.Today,
            options.StartDateMin,
            options.StartDateMax,
            options.InsuredValueMin,
            options.InsuredValueMax,
            options.BusinessNameMaxLength,
            options.BusinessTypes.Select(type => new BusinessTypeOptionDto(type.Code, type.Name, type.RatePerThousand)).ToArray(),
            new RatingParametersDto(
                options.Rating.LargeValueThreshold,
                options.Rating.LargeValueLoadingPercent,
                options.Rating.MinimumPremium),
            options.ReviewThreshold);
    }
}
