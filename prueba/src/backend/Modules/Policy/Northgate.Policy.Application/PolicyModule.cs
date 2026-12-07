using System.Globalization;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Money;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;
using Northgate.Policy.Domain;
using Northgate.Quoting.Contracts;

namespace Northgate.Policy.Application;

/// <summary>The Policy module's use cases behind <see cref="IPolicyModule"/>.</summary>
internal sealed class PolicyModule(BusinessCalendar calendar, IQuotingModule quoting, IPolicyStore store) : IPolicyModule
{
    public PolicyOptions GetPolicyOptions() => new(IssueRules.AgentNameMaxLength);

    public async Task<QuoteToIssueResult> FindQuoteToIssueAsync(string? reference, CancellationToken cancellationToken)
    {
        var today = calendar.BusinessDateOf(calendar.Now);
        var check = await CheckQuoteAsync(reference, today, cancellationToken).ConfigureAwait(false);
        if (check.Created is not { } created)
        {
            return new QuoteToIssueResult(null);
        }

        // The status follows the same check as an issue (data-model.md "Quote status"), so
        // blockedBy is exactly the error an issue would get today.
        var status = check.PolicyNumber is not null ? QuoteIssueStatus.Issued
            : check.Error?.Code == PolicyErrorCode.QuoteExpired ? QuoteIssueStatus.Expired
            : QuoteIssueStatus.Valid;
        return new QuoteToIssueResult(new QuoteToIssue(created, status, check.PolicyNumber, check.Error));
    }

    public async Task<IssuePolicyResult> IssuePolicyAsync(IssuePolicy request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // One reading of the clock per request: every rule and the record share one business
        // day (003 EC-002, research P-07).
        var now = calendar.Now;
        var today = calendar.BusinessDateOf(now);

        // Field errors: all of them, at most one per field (EC-012).
        var fieldErrors = new List<PolicyError>(2);
        var hasReference = !string.IsNullOrWhiteSpace(request.QuoteReference);
        if (!hasReference)
        {
            fieldErrors.Add(IssueRules.QuoteReferenceRequired());
        }
        var (_, nameError) = IssueRules.CheckAgentName(request.AgentName);
        if (nameError is not null)
        {
            fieldErrors.Add(nameError);
        }

        // Quote errors: checked whenever a reference is present; the first one wins.
        var check = hasReference
            ? await CheckQuoteAsync(request.QuoteReference, today, cancellationToken).ConfigureAwait(false)
            : QuoteCheck.NotChecked;
        var quoteError = check.Error;

        if (fieldErrors.Count > 0)
        {
            return IssuePolicyResult.Rejected(IssueFailure.Invalid, quoteError is null ? fieldErrors : [.. fieldErrors, quoteError]);
        }
        if (quoteError is not null)
        {
            return IssuePolicyResult.Rejected(check.Failure!.Value, [quoteError]);
        }

        var decision = Domain.Policy.Issue(check.Quote!, request.AgentName, now, calendar);
        var policy = decision.Policy
            ?? throw new InvalidOperationException("The issue rules passed, so the policy must be issued.");
        try
        {
            await store.AddAsync(policy, cancellationToken).ConfigureAwait(false);
        }
        catch (DuplicateQuoteException)
        {
            // Another request issued the quote between our check and our save; the unique index
            // stopped this one (FR-004, research P-04). Answer as if the check had seen it.
            return await LostRaceAsync(policy.QuoteReference, cancellationToken).ConfigureAwait(false);
        }
        return IssuePolicyResult.Issued(ToIssued(policy, today));
    }

    public Task<EndorsePolicyResult> EndorsePolicyAsync(EndorsePolicy request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var fieldErrors = new List<PolicyError>(3);
        if (quoting.CheckInsuredValue(request.InsuredValue) is { } valueError)
        {
            fieldErrors.Add(new PolicyError(valueError.Code, valueError.Field, valueError.Message));
        }
        return ChangeAsync(
            request.PolicyNumber, request.EffectiveDate, request.AgentName, fieldErrors,
            (policy, date, name, now) => policy.Endorse(Money.WithCents(request.InsuredValue!.Value), date, name, now, calendar),
            cancellationToken);
    }

    public async Task<IssuedPolicy?> GetPolicyAsync(string? policyNumber, CancellationToken cancellationToken)
    {
        var policy = Domain.Policy.TryParseNumber(policyNumber, out var id)
            ? await store.FindAsync(id, cancellationToken).ConfigureAwait(false)
            : null;
        return policy is null ? null : ToIssued(policy, calendar.BusinessDateOf(calendar.Now));
    }

    public async Task<PolicySearchResult> SearchPoliciesAsync(PolicySearch request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new List<PolicyError>(3);
        if (!TryParseCount(request.Page, 1, int.MaxValue, 1, out var page))
        {
            errors.Add(new PolicyError(PolicyErrorCode.SearchPageInvalid, "page", PolicyErrorCode.Messages.SearchPageInvalid));
        }
        if (!TryParseCount(request.PageSize, 1, MaxPageSize, DefaultPageSize, out var pageSize))
        {
            errors.Add(new PolicyError(PolicyErrorCode.SearchPageInvalid, "pageSize", PolicyErrorCode.Messages.SearchPageInvalid));
        }
        if (!TryParseStatus(request.Status, out var status))
        {
            errors.Add(new PolicyError(PolicyErrorCode.SearchStatusInvalid, "status", PolicyErrorCode.Messages.SearchStatusInvalid));
        }
        if (errors.Count > 0)
        {
            return PolicySearchResult.Rejected(errors);
        }

        var today = calendar.BusinessDateOf(calendar.Now);
        var text = request.Text?.Trim();
        int? id = Domain.Policy.TryParseNumber(text, out var number) ? number : null;
        var skip = (long)(page - 1) * pageSize;
        var (items, total) = await store.SearchAsync(
            id, id is null ? text : null, status, today, skip > int.MaxValue ? int.MaxValue : (int)skip, pageSize, cancellationToken)
            .ConfigureAwait(false);
        return PolicySearchResult.Found(new PolicySearchPage(
            items.Select(policy => new PolicySummary(
                Domain.Policy.NumberFor(policy.Id),
                policy.BusinessName,
                policy.StatusOn(today),
                policy.StartDate,
                policy.TermEndDate,
                Money.WithCents(policy.PremiumInForceOn(today)))).ToArray(),
            page,
            pageSize,
            total,
            (total + pageSize - 1) / pageSize));
    }

    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    /// <summary>Empty means any status; otherwise ACTIVE, CANCELLED or EXPIRED, ignoring case.</summary>
    private static bool TryParseStatus(string? text, out PolicyStatus? status)
    {
        status = text?.Trim().ToUpperInvariant() switch
        {
            null or "" => null,
            "ACTIVE" => PolicyStatus.Active,
            "CANCELLED" => PolicyStatus.Cancelled,
            "EXPIRED" => PolicyStatus.Expired,
            _ => null,
        };
        return status is not null || string.IsNullOrWhiteSpace(text);
    }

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

    public Task<EndorsePolicyResult> CancelPolicyAsync(CancelPolicy request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        // The reason is a field like the date and name: all their errors are listed together
        // (009:EC-003). ChangeAsync returns before the change runs when reasonError is set, so
        // the change only ever sees a checked reason.
        var (reason, reasonError) = EndorseRules.CheckReason(request.Reason);
        return ChangeAsync(
            request.PolicyNumber, request.EffectiveDate, request.AgentName, [],
            (policy, date, name, now) => policy.Cancel(date, name, reason!, now, calendar),
            cancellationToken,
            reasonError);
    }

    /// <summary>
    /// A change of a saved policy (004, 005): every field error in request order (a
    /// cancellation's reason last, 009), then POLICY_NOT_FOUND, then the
    /// change's first rule error; saved all or nothing, a lost race as POLICY_CHANGED_CONCURRENTLY.
    /// </summary>
    private async Task<EndorsePolicyResult> ChangeAsync(
        string? policyNumber,
        string? effectiveDateText,
        string? agentName,
        List<PolicyError> fieldErrors,
        Func<Domain.Policy, DateOnly, string, DateTimeOffset, PolicyError?> change,
        CancellationToken cancellationToken,
        PolicyError? lastFieldError = null)
    {
        var now = calendar.Now;
        if (!DateOnly.TryParseExact(effectiveDateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var effectiveDate))
        {
            fieldErrors.Add(new PolicyError(PolicyErrorCode.EffectiveDateRequired, "effectiveDate", PolicyErrorCode.Messages.EffectiveDateRequired));
        }
        var (name, nameError) = IssueRules.CheckAgentName(agentName);
        if (nameError is not null)
        {
            fieldErrors.Add(nameError);
        }
        if (lastFieldError is not null)
        {
            fieldErrors.Add(lastFieldError);
        }
        if (fieldErrors.Count > 0 || name is null)
        {
            return EndorsePolicyResult.Rejected(EndorseFailure.Invalid, fieldErrors);
        }

        var policy = Domain.Policy.TryParseNumber(policyNumber, out var id)
            ? await store.FindForChangeAsync(id, cancellationToken).ConfigureAwait(false)
            : null;
        if (policy is null)
        {
            return EndorsePolicyResult.Rejected(EndorseFailure.PolicyNotFound,
                [new PolicyError(PolicyErrorCode.PolicyNotFound, null, PolicyErrorCode.Messages.PolicyNotFound)]);
        }

        if (change(policy, effectiveDate, name, now) is { } ruleError)
        {
            return EndorsePolicyResult.Rejected(EndorseFailure.NotEndorsable, [ruleError]);
        }
        try
        {
            await store.SaveChangesAsync(policy, cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrentChangeException)
        {
            return EndorsePolicyResult.Rejected(EndorseFailure.ChangedConcurrently,
                [new PolicyError(PolicyErrorCode.PolicyChangedConcurrently, null, PolicyErrorCode.Messages.PolicyChangedConcurrently)]);
        }
        return EndorsePolicyResult.Endorsed(ToIssued(policy, calendar.BusinessDateOf(now)));
    }

    private async Task<IssuePolicyResult> LostRaceAsync(string quoteReference, CancellationToken cancellationToken)
    {
        var number = await store.FindPolicyNumberAsync(quoteReference, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"The unique index refused a second policy for {quoteReference}, so the first must exist.");
        return IssuePolicyResult.Rejected(IssueFailure.AlreadyIssued, [IssueRules.QuoteAlreadyIssued(quoteReference, number)]);
    }

    /// <summary>
    /// The quote errors in their order (error-codes.md): not found, already issued, then the
    /// quote's own rules. Shared by the issue and the lookup, so they cannot disagree.
    /// </summary>
    private sealed record QuoteCheck(CreatedQuote? Created, IssuableQuote? Quote, string? PolicyNumber, PolicyError? Error, IssueFailure? Failure)
    {
        public static readonly QuoteCheck NotChecked = new(null, null, null, null, null);
    }

    // Quoting says whether review is needed and what was decided; issuing needs no review or an approval.
    private static QuoteReviewState ReviewStateOf(QuoteReviewStatus review) => review switch
    {
        { Needed: false } => QuoteReviewState.NotNeeded,
        { Decision: ReviewDecision.Approved } => QuoteReviewState.Approved,
        { Decision: ReviewDecision.Declined } => QuoteReviewState.Declined,
        _ => QuoteReviewState.Pending,
    };

    private async Task<QuoteCheck> CheckQuoteAsync(string? reference, DateOnly today, CancellationToken cancellationToken)
    {
        var created = await quoting.FindQuoteAsync(reference, cancellationToken).ConfigureAwait(false);
        if (created is null)
        {
            return new QuoteCheck(null, null, null, IssueRules.QuoteNotFound(), IssueFailure.QuoteNotFound);
        }

        var number = await store.FindPolicyNumberAsync(created.Reference, cancellationToken).ConfigureAwait(false);
        if (number is not null)
        {
            return new QuoteCheck(created, null, number, IssueRules.QuoteAlreadyIssued(created.Reference, number), IssueFailure.AlreadyIssued);
        }

        var quote = ToIssuable(created);
        var ruleError = IssueRules.CheckQuote(quote, today);
        return new QuoteCheck(created, quote, null, ruleError, ruleError is null ? null : IssueFailure.NotIssuable);
    }

    private static IssuableQuote ToIssuable(CreatedQuote created) => new(
        created.Reference,
        created.BusinessName,
        created.BusinessType,
        created.InsuredValue,
        created.StartDate,
        created.TermEndDate,
        created.Breakdown,
        created.ValidUntil,
        ReviewStateOf(created.Review));

    public async Task<QuoteSearchItemResult> SearchQuotesAsync(QuoteSearch request, CancellationToken cancellationToken)
    {
        var found = await quoting.SearchQuotesAsync(request, cancellationToken).ConfigureAwait(false);
        if (found.Page is not { } page)
        {
            return QuoteSearchItemResult.Rejected(
                found.Errors.Select(error => new PolicyError(error.Code, error.Field, error.Message)).ToArray());
        }

        var today = calendar.BusinessDateOf(calendar.Now);
        var numbers = await store.FindPolicyNumbersAsync(
            page.Items.Select(quote => quote.Reference).ToArray(), cancellationToken).ConfigureAwait(false);
        return QuoteSearchItemResult.Found(new QuoteSearchItemPage(
            page.Items.Select(quote =>
            {
                var number = numbers.GetValueOrDefault(quote.Reference);
                // As FindQuoteToIssueAsync: issued, else expired when an issue would be refused as
                // expired today, else valid.
                var status = number is not null ? QuoteIssueStatus.Issued
                    : IssueRules.CheckQuote(ToIssuable(quote), today)?.Code == PolicyErrorCode.QuoteExpired ? QuoteIssueStatus.Expired
                    : QuoteIssueStatus.Valid;
                return new QuoteSearchItem(
                    quote.Reference,
                    quote.BusinessName,
                    quote.CreatedOn,
                    quote.Breakdown.AnnualPremium,
                    quote.Review.Needed,
                    quote.Review.Decision,
                    status,
                    number);
            }).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems,
            page.TotalPages));
    }

    // Amounts always carry 2 decimals.
    private IssuedPolicy ToIssued(Domain.Policy policy, DateOnly today) => new(
        policy.Number ?? throw new InvalidOperationException("Only a saved policy has a number."),
        policy.QuoteReference,
        policy.BusinessName,
        policy.BusinessType,
        Money.WithCents(policy.InsuredValue),
        policy.StartDate,
        policy.TermEndDate,
        policy.StatusOn(today),
        Money.WithCents(policy.PremiumInForceOn(today)),
        policy.IssuedOn,
        [.. policy.Versions.Select(version => new PolicyVersionView(
            version.Number,
            version.EffectiveDate,
            Money.WithCents(version.InsuredValue),
            new PremiumBreakdown(
                Money.WithCents(version.BasePremium),
                Money.WithCents(version.LargeValueLoading),
                Money.WithCents(version.MinimumAdjustment),
                Money.WithCents(version.AnnualPremium))))],
        [.. policy.Movements.Select(movement => new PremiumMovementView(
            movement.Type,
            movement.EffectiveDate,
            Money.WithCents(movement.Amount),
            movement.RecordedBy,
            movement.RecordedAt,
            calendar.BusinessDateOf(movement.RecordedAt),
            movement.Reason))]);
}
