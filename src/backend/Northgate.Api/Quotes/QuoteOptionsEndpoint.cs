using Northgate.Domain.Calendar;
using Northgate.Domain.Quotes;
using Northgate.Domain.Rating;

namespace Northgate.Api.Quotes;

/// <summary>
/// GET /api/quote-options: lets the frontend build the form without hard-coding rates or
/// computing "today" in the browser (FR-004, FR-005, FR-006).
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

    private static QuoteOptionsDto Handle(BusinessCalendar calendar)
    {
        var window = calendar.StartDateWindow;
        return new QuoteOptionsDto(
            calendar.Today,
            window.Min,
            window.Max,
            QuoteRequestValidator.InsuredValueMin,
            QuoteRequestValidator.InsuredValueMax,
            RateTable.All.Select(entry => new BusinessTypeOptionDto(entry.Type, entry.Name, entry.RatePerThousand)).ToArray());
    }
}
