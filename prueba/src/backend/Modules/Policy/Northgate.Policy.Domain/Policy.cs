using System.Globalization;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;

namespace Northgate.Policy.Domain;

/// <summary>Either the issued policy or the errors that stopped it; never both.</summary>
public sealed record IssueDecision(Policy? Policy, IReadOnlyList<PolicyError> Errors);

/// <summary>
/// A policy issued from a quote: its cover, term and premium copied from the quote, version 1
/// and the issue movement (003 FR-006..FR-011). Append-only: nothing here changes it.
/// </summary>
public sealed class Policy
{
    private readonly List<PolicyVersion> _versions = [];
    private readonly List<PremiumMovement> _movements = [];

    // For the persistence layer only; values are set through Issue.
    private Policy()
    {
        QuoteReference = string.Empty;
        BusinessName = string.Empty;
    }

    /// <summary>Database identity; 0 until the policy is saved.</summary>
    public int Id { get; private set; }

    /// <summary>Policy number, P-000001, once the policy is saved (003 FR-007).</summary>
    public string? Number => Id == 0 ? null : NumberFor(Id);

    public string QuoteReference { get; private set; }
    public string BusinessName { get; private set; }
    public BusinessType BusinessType { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly TermEndDate { get; private set; }
    public DateTimeOffset IssuedAt { get; private set; }
    public DateOnly IssuedOn { get; private set; }

    public IReadOnlyList<PolicyVersion> Versions => _versions.AsReadOnly();
    public IReadOnlyList<PremiumMovement> Movements => _movements.AsReadOnly();

    /// <summary>
    /// Derived from the movements: issued and nothing since means Active, even before cover
    /// starts (003 EC-010). R04 and R06 add the other statuses.
    /// </summary>
    public PolicyStatus Status =>
        _movements.Exists(movement => movement.Type == PremiumMovementType.Cancellation) ? PolicyStatus.Cancelled
        : _movements.Exists(movement => movement.Type == PremiumMovementType.Issue) ? PolicyStatus.Active
        : throw new InvalidOperationException("A policy has a status only once it is issued.");

    public PolicyVersion LatestVersion => _versions.MaxBy(version => version.Number)
        ?? throw new InvalidOperationException("A policy has at least one version.");

    public decimal InsuredValue => LatestVersion.InsuredValue;

    /// <summary>The annual premium of the latest version; 0.00 once cancelled (005 FR-004).</summary>
    public decimal PremiumInForce => Status == PolicyStatus.Cancelled ? 0.00m : LatestVersion.AnnualPremium;

    /// <summary>
    /// The status as an agent sees it on <paramref name="today"/> (007 FR-005, EC-003): Cancelled,
    /// else Expired from the day after the term end date, else Active.
    /// </summary>
    public PolicyStatus StatusOn(DateOnly today) =>
        Status == PolicyStatus.Cancelled ? PolicyStatus.Cancelled
        : today > TermEndDate ? PolicyStatus.Expired
        : PolicyStatus.Active;

    /// <summary>The latest annual premium while Active on <paramref name="today"/>; 0.00 otherwise.</summary>
    public decimal PremiumInForceOn(DateOnly today) =>
        StatusOn(today) == PolicyStatus.Active ? LatestVersion.AnnualPremium : 0.00m;

    public static string NumberFor(int id) => string.Create(CultureInfo.InvariantCulture, $"P-{id:D6}");

    /// <summary>
    /// The database identity behind a policy number: trimmed, case ignored, P- and digits
    /// (004 research R-03). False for anything else.
    /// </summary>
    public static bool TryParseNumber(string? number, out int id)
    {
        id = 0;
        var text = number?.Trim();
        return text is { Length: > 2 }
            && text.StartsWith("P-", StringComparison.OrdinalIgnoreCase)
            && text[2..].All(char.IsAsciiDigit)
            && int.TryParse(text[2..], NumberStyles.None, CultureInfo.InvariantCulture, out id)
            && id > 0;
    }

    /// <summary>
    /// Issues a policy from <paramref name="quote"/> at <paramref name="now"/>, the request's one
    /// clock reading. Reports every agent-name error and the first quote error, in that order
    /// (003 EC-012); otherwise returns the policy with version 1 and the issue movement.
    /// </summary>
    public static IssueDecision Issue(IssuableQuote quote, string? agentName, DateTimeOffset now, BusinessCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(quote);
        ArgumentNullException.ThrowIfNull(calendar);

        var today = calendar.BusinessDateOf(now);
        var (name, nameError) = IssueRules.CheckAgentName(agentName);
        var quoteError = IssueRules.CheckQuote(quote, today);

        var errors = new List<PolicyError>(2);
        if (nameError is not null)
        {
            errors.Add(nameError);
        }
        if (quoteError is not null)
        {
            errors.Add(quoteError);
        }
        if (errors.Count > 0 || name is null)
        {
            return new IssueDecision(null, errors);
        }

        var policy = new Policy
        {
            QuoteReference = quote.Reference,
            BusinessName = quote.BusinessName,
            BusinessType = quote.BusinessType,
            StartDate = quote.StartDate,
            TermEndDate = quote.TermEndDate,
            IssuedAt = now,
            IssuedOn = today,
        };
        policy._versions.Add(new PolicyVersion(1, quote.StartDate, quote.InsuredValue, quote.Breakdown));
        policy._movements.Add(new PremiumMovement(
            PremiumMovementType.Issue,
            1,
            quote.StartDate,
            quote.Breakdown.AnnualPremium,
            name,
            now,
            $"Issued from quote {quote.Reference}"));
        policy.AssertInvariants();
        return new IssueDecision(policy, []);
    }

    /// <summary>
    /// Endorses the policy (004): rates <paramref name="insuredValue"/> for the policy's business
    /// type and appends version N+1 and one ENDORSEMENT movement with the prorated difference.
    /// The value and the name are already valid; returns the first rule error, or null when
    /// endorsed. Nothing earlier changes.
    /// </summary>
    public PolicyError? Endorse(decimal insuredValue, DateOnly effectiveDate, string agentName, DateTimeOffset now, BusinessCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        var current = LatestVersion;
        var error = EndorseRules.Check(this, current, insuredValue, effectiveDate, calendar.BusinessDateOf(now));
        if (error is not null)
        {
            return error;
        }

        var breakdown = PremiumCalculator.Calculate(BusinessType, insuredValue);
        var number = current.Number + 1;
        _versions.Add(new PolicyVersion(number, effectiveDate, insuredValue, breakdown));
        _movements.Add(new PremiumMovement(
            PremiumMovementType.Endorsement,
            number,
            effectiveDate,
            EndorseRules.ProratedAmount(current.AnnualPremium, breakdown.AnnualPremium, effectiveDate, StartDate, TermEndDate),
            agentName,
            now,
            EndorseRules.Reason(current.InsuredValue, insuredValue)));
        AssertInvariants();
        return null;
    }

    /// <summary>
    /// Cancels the policy (005): the R03 date rules, then one CANCELLATION movement refunding
    /// the premium in force for the days remaining. Returns the first rule error, or null.
    /// </summary>
    public PolicyError? Cancel(DateOnly effectiveDate, string agentName, string reason, DateTimeOffset now, BusinessCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(calendar);
        // The domain keeps its own rule (009:FR-002): trimmed, 1–500. Callers check it first.
        var (checkedReason, reasonError) = EndorseRules.CheckReason(reason);
        if (reasonError is not null)
        {
            throw new ArgumentException(reasonError.Message, nameof(reason));
        }
        var current = LatestVersion;
        var error = EndorseRules.CheckChange(this, current, effectiveDate, calendar.BusinessDateOf(now));
        if (error is not null)
        {
            return error;
        }

        _movements.Add(new PremiumMovement(
            PremiumMovementType.Cancellation,
            current.Number,
            effectiveDate,
            EndorseRules.ProratedAmount(current.AnnualPremium, 0.00m, effectiveDate, StartDate, TermEndDate),
            agentName,
            now,
            checkedReason!));
        return null;
    }

    private void AssertInvariants()
    {
        foreach (var version in _versions)
        {
            if (version.BasePremium + version.LargeValueLoading + version.MinimumAdjustment != version.AnnualPremium)
            {
                throw new InvalidOperationException("Breakdown lines must add up to the annual premium.");
            }
        }
        foreach (var movement in _movements.Where(movement => movement.Type == PremiumMovementType.Issue))
        {
            if (movement.Amount != _versions.Single(version => version.Number == movement.VersionNumber).AnnualPremium)
            {
                throw new InvalidOperationException("The issue movement must carry the version's annual premium.");
            }
        }
    }
}
