using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Application;

/// <summary>The Quoting module's use cases behind <see cref="IQuotingModule"/>.</summary>
internal sealed class QuotingModule(BusinessCalendar calendar) : IQuotingModule
{
    public QuoteOptions GetQuoteOptions()
    {
        // One reading of the clock: today and the window share one business day.
        var today = calendar.Today;
        var window = BusinessCalendar.StartDateWindowOn(today);
        return new QuoteOptions(
            today,
            window.Min,
            window.Max,
            QuoteRequestValidator.InsuredValueMin,
            QuoteRequestValidator.InsuredValueMax,
            QuoteRequestValidator.BusinessNameMaxLength,
            RateTable.All.Select(entry => new BusinessTypeOption(entry.Type, entry.Name, entry.RatePerThousand)).ToArray(),
            new RatingParameters(
                PremiumCalculator.LargeValueThreshold,
                PremiumCalculator.LargeValueLoadingPercent,
                PremiumCalculator.MinimumPremium));
    }

    // Not called yet: POST /api/quotes moves here in 002 T019.
    public Task<CreateQuoteResult> CreateQuoteAsync(CreateQuote request, CancellationToken cancellationToken) =>
        throw new NotSupportedException("CreateQuoteAsync is implemented in 002 T019.");
}
