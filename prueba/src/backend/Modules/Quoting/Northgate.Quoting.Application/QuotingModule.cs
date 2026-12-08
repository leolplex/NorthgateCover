using System.Globalization;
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
        ToReviewStatus(quote));

    private static QuoteReviewStatus ToReviewStatus(Quote quote) => (quote.ReviewRequirement, quote.Review) switch
    {
        (null, _) => QuoteReviewStatus.NotNeeded,
        ({ } requirement, null) => QuoteReviewStatus.NotNeeded with { Needed = true, Threshold = Money.WithCents(requirement.Threshold) },
        ({ } requirement, { } review) => new QuoteReviewStatus(
            true, Money.WithCents(requirement.Threshold), review.Decision, review.ReviewerName, review.ReviewedOn, review.Reason),
    };

    public async Task<ReviewQuoteResult> ReviewQuoteAsync(ReviewQuote request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (review, errors) = ReviewRules.Check(request.Decision, request.ReviewerName, request.Reason);
        if (review is null)
        {
            return ReviewQuoteResult.Refused(ReviewFailure.Invalid, errors);
        }

        var quote = Quote.TryParseReference(request.Reference, out var id)
            ? await store.FindAsync(id, cancellationToken).ConfigureAwait(false)
            : null;
        if (quote is null)
        {
            return ReviewQuoteResult.Refused(ReviewFailure.QuoteNotFound, [QuoteNotFound()]);
        }

        // One reading of the clock: the expiry check and the review date share one business day.
        var now = calendar.Now;
        if (ReviewRules.CheckQuote(quote, calendar.BusinessDateOf(now)) is { } rule)
        {
            return ReviewQuoteResult.Refused(ReviewFailure.NotReviewable, [rule]);
        }
        var reference = quote.Reference!;
        if (quote.Review is not null)
        {
            return ReviewQuoteResult.Refused(ReviewFailure.AlreadyReviewed, [ReviewRules.AlreadyReviewed(reference)]);
        }

        try
        {
            await store.AddReviewAsync(QuoteReview.Create(quote, review, calendar, now), cancellationToken).ConfigureAwait(false);
        }
        catch (DuplicateReviewException)
        {
            // A concurrent review was saved first; it is kept (008:EC-001).
            return ReviewQuoteResult.Refused(ReviewFailure.AlreadyReviewed, [ReviewRules.AlreadyReviewed(reference)]);
        }

        var reviewed = await store.FindAsync(id, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Quote {reference} disappeared after its review was saved.");
        return ReviewQuoteResult.Reviewed(ToCreated(reviewed));
    }

    // 404 body: field null, as for the quote lookup (003 QUOTE_NOT_FOUND).
    private static QuoteError QuoteNotFound() => new(QuoteErrorCode.QuoteNotFound, null, QuoteErrorCode.Messages.QuoteNotFound);

    public QuoteError? CheckInsuredValue(decimal? insuredValue) => QuoteRequestValidator.CheckInsuredValue(insuredValue);

    public async Task<QuoteSearchResult> SearchQuotesAsync(QuoteSearch request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new List<QuoteError>(2);
        if (!TryParseCount(request.Page, 1, int.MaxValue, 1, out var page))
        {
            errors.Add(new QuoteError(QuoteErrorCode.SearchPageInvalid, "page", QuoteErrorCode.Messages.SearchPageInvalid));
        }
        if (!TryParseCount(request.PageSize, 1, MaxPageSize, DefaultPageSize, out var pageSize))
        {
            errors.Add(new QuoteError(QuoteErrorCode.SearchPageInvalid, "pageSize", QuoteErrorCode.Messages.SearchPageInvalid));
        }
        if (errors.Count > 0)
        {
            return QuoteSearchResult.Rejected(errors);
        }

        var text = request.Text?.Trim();
        int? id = null;
        if (Quote.LooksLikeReference(text))
        {
            // That reference only; one no quote can have finds nothing (011:EC-002).
            if (!Quote.TryParseReference(text, out var parsed))
            {
                return QuoteSearchResult.Found(new QuoteSearchPage([], page, pageSize, 0, 0));
            }
            id = parsed;
        }
        var skip = (long)(page - 1) * pageSize;
        var (items, total) = await store.SearchAsync(
            id, id is null ? text : null, skip > int.MaxValue ? int.MaxValue : (int)skip, pageSize, cancellationToken)
            .ConfigureAwait(false);
        return QuoteSearchResult.Found(new QuoteSearchPage(
            items.Select(ToCreated).ToArray(), page, pageSize, total, (total + pageSize - 1) / pageSize));
    }

    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    /// <summary>Empty means <paramref name="fallback"/>; otherwise a whole number from min to max.</summary>
    private static bool TryParseCount(string? text, int min, int max, int fallback, out int value)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            value = fallback;
            return true;
        }
        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value)
            && value >= min && value <= max;
    }
}
