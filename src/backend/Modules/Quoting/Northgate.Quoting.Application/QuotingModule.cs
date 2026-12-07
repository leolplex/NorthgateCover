using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Money;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Domain;

namespace Northgate.Quoting.Application;

/// <summary>The Quoting module's use cases behind <see cref="IQuotingModule"/>.</summary>
internal sealed class QuotingModule(
    BusinessCalendar calendar,
    QuoteRequestValidator validator,
    IQuoteStore store,
    ReviewOptions review) : IQuotingModule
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
                PremiumCalculator.MinimumPremium),
            Money.WithCents(review.InsuredValueThreshold));
    }

    public async Task<CreateQuoteResult> CreateQuoteAsync(CreateQuote request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // One reading of the clock per request: validation and creation share one business day
        // (001 EC-008, 002 EC-001).
        var now = calendar.Now;
        var validation = validator.Validate(
            new QuoteRequest(request.BusinessName, request.BusinessType, request.InsuredValue, request.StartDate), now);
        if (validation.Value is not { } valid)
        {
            return CreateQuoteResult.Rejected(validation.Errors);
        }

        var quote = Quote.Create(valid.BusinessName, valid.BusinessType, valid.InsuredValue, valid.StartDate, calendar, now, review.InsuredValueThreshold);
        await store.AddAsync(quote, cancellationToken).ConfigureAwait(false);
        return CreateQuoteResult.Created(ToCreated(quote));
    }

    public async Task<CreatedQuote?> FindQuoteAsync(string? reference, CancellationToken cancellationToken)
    {
        if (!Quote.TryParseReference(reference, out var id))
        {
            return null;
        }

        var quote = await store.FindAsync(id, cancellationToken).ConfigureAwait(false);
        return quote is null ? null : ToCreated(quote);
    }

    // Amounts always carry 2 decimals: 200000 becomes 200000.00.
    private static CreatedQuote ToCreated(Quote quote) => new(
        quote.Reference ?? throw new InvalidOperationException("Only a saved quote has a reference."),
        quote.BusinessName,
        quote.BusinessType,
        Money.WithCents(quote.InsuredValue),
        quote.StartDate,
        quote.TermEndDate,
        new PremiumBreakdown(
            Money.WithCents(quote.BasePremium),
            Money.WithCents(quote.LargeValueLoading),
            Money.WithCents(quote.MinimumAdjustment),
            Money.WithCents(quote.AnnualPremium)),
        quote.CreatedOn,
        quote.ValidUntil,
        quote.ReviewRequirement is { } requirement
            ? QuoteReviewStatus.NotNeeded with { Needed = true, Threshold = Money.WithCents(requirement.Threshold) }
            : QuoteReviewStatus.NotNeeded);

    public QuoteError? CheckInsuredValue(decimal? insuredValue) => QuoteRequestValidator.CheckInsuredValue(insuredValue);
}
