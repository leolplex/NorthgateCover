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
        var (quote, quoteError, quoteFailure) = hasReference
            ? await CheckQuoteAsync(request.QuoteReference, today, cancellationToken).ConfigureAwait(false)
            : (null, null, (IssueFailure?)null);

        if (fieldErrors.Count > 0)
        {
            return IssuePolicyResult.Rejected(IssueFailure.Invalid, quoteError is null ? fieldErrors : [.. fieldErrors, quoteError]);
        }
        if (quoteError is not null)
        {
            return IssuePolicyResult.Rejected(quoteFailure!.Value, [quoteError]);
        }

        var decision = Domain.Policy.Issue(quote!, request.AgentName, now, calendar);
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
        return IssuePolicyResult.Issued(ToIssued(policy));
    }

    private async Task<IssuePolicyResult> LostRaceAsync(string quoteReference, CancellationToken cancellationToken)
    {
        var winner = await store.FindByQuoteReferenceAsync(quoteReference, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"The unique index refused a second policy for {quoteReference}, so the first must exist.");
        var number = winner.Number ?? throw new InvalidOperationException("A saved policy has a number.");
        return IssuePolicyResult.Rejected(IssueFailure.AlreadyIssued, [IssueRules.QuoteAlreadyIssued(quoteReference, number)]);
    }

    private async Task<(IssuableQuote? Quote, PolicyError? Error, IssueFailure? Failure)> CheckQuoteAsync(
        string? reference, DateOnly today, CancellationToken cancellationToken)
    {
        var created = await quoting.FindQuoteAsync(reference, cancellationToken).ConfigureAwait(false);
        if (created is null)
        {
            return (null, IssueRules.QuoteNotFound(), IssueFailure.QuoteNotFound);
        }

        var existing = await store.FindByQuoteReferenceAsync(created.Reference, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            var number = existing.Number ?? throw new InvalidOperationException("A saved policy has a number.");
            return (null, IssueRules.QuoteAlreadyIssued(created.Reference, number), IssueFailure.AlreadyIssued);
        }

        var quote = new IssuableQuote(
            created.Reference,
            created.BusinessName,
            created.BusinessType,
            created.InsuredValue,
            created.StartDate,
            created.TermEndDate,
            created.Breakdown,
            created.ValidUntil);
        var ruleError = IssueRules.CheckQuote(quote, today);
        return ruleError is null ? (quote, null, null) : (quote, ruleError, IssueFailure.NotIssuable);
    }

    // Amounts always carry 2 decimals.
    private static IssuedPolicy ToIssued(Domain.Policy policy) => new(
        policy.Number ?? throw new InvalidOperationException("Only a saved policy has a number."),
        policy.QuoteReference,
        policy.BusinessName,
        policy.BusinessType,
        Money.WithCents(policy.InsuredValue),
        policy.StartDate,
        policy.TermEndDate,
        policy.Status,
        Money.WithCents(policy.PremiumInForce),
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
            movement.Reason))]);
}
