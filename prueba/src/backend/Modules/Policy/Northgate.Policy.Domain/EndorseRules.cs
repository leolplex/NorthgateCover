using System.Globalization;
using Northgate.BuildingBlocks.Money;
using Northgate.Policy.Contracts;

namespace Northgate.Policy.Domain;

/// <summary>The endorsement rules and the prorated amount (004 FR-002, FR-004, US2).</summary>
public static class EndorseRules
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// The first rule the endorsement breaks, in the order of data-model.md: not active, date
    /// out of term, date before the current version, no change. Null when it may go ahead.
    /// </summary>
    public static PolicyError? Check(Policy policy, PolicyVersion current, decimal insuredValue, DateOnly effectiveDate, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (CheckChange(policy, current, effectiveDate, today) is { } error)
        {
            return error;
        }
        if (insuredValue == current.InsuredValue)
        {
            return new(PolicyErrorCode.EndorsementNoChange, "insuredValue",
                PolicyErrorCode.Messages.EndorsementNoChange.Replace("{insuredValue}", Amount(insuredValue), StringComparison.Ordinal));
        }
        return null;
    }

    /// <summary>
    /// The rules every change shares, endorsement or cancellation (004 FR-002, 005 FR-002,
    /// FR-005): Active, then the effective date within the term and not before the current version.
    /// </summary>
    public static PolicyError? CheckChange(Policy policy, PolicyVersion current, DateOnly effectiveDate, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(current);
        if (policy.Status != PolicyStatus.Active)
        {
            return new(PolicyErrorCode.PolicyNotActive, null,
                PolicyErrorCode.Messages.PolicyNotActive.Replace("{policyNumber}", policy.Number, StringComparison.Ordinal));
        }
        var earliest = today > policy.StartDate ? today : policy.StartDate;
        if (effectiveDate < earliest || effectiveDate > policy.TermEndDate)
        {
            return new(PolicyErrorCode.EndorsementDateOutOfTerm, "effectiveDate",
                PolicyErrorCode.Messages.EndorsementDateOutOfTerm
                    .Replace("{earliest}", Iso(earliest), StringComparison.Ordinal)
                    .Replace("{termEndDate}", Iso(policy.TermEndDate), StringComparison.Ordinal));
        }
        if (effectiveDate < current.EffectiveDate)
        {
            return new(PolicyErrorCode.EndorsementDateBeforeCurrentVersion, "effectiveDate",
                PolicyErrorCode.Messages.EndorsementDateBeforeCurrentVersion
                    .Replace("{currentEffectiveDate}", Iso(current.EffectiveDate), StringComparison.Ordinal));
        }
        return null;
    }

    /// <summary>
    /// (new − old) × days remaining ÷ days in term, both counts inclusive, rounded once to cents
    /// half-to-even (004 FR-004, research R-01). Negative is a return premium.
    /// </summary>
    public static decimal ProratedAmount(decimal oldPremium, decimal newPremium, DateOnly effectiveDate, DateOnly startDate, DateOnly termEndDate)
    {
        var daysInTerm = termEndDate.DayNumber - startDate.DayNumber + 1;
        var daysRemaining = termEndDate.DayNumber - effectiveDate.DayNumber + 1;
        return Money.WithCents(decimal.Round((newPremium - oldPremium) * daysRemaining / daysInTerm, 2, MidpointRounding.ToEven));
    }

    /// <summary>The longest cancellation reason, after trimming (009:FR-002).</summary>
    public static int ReasonMaxLength => 500;

    /// <summary>
    /// The cancellation reason trimmed, or CANCELLATION_REASON_REQUIRED when it is missing, blank
    /// or longer than <see cref="ReasonMaxLength"/> (009:FR-002, EC-002).
    /// </summary>
    public static (string? Reason, PolicyError? Error) CheckReason(string? reason)
    {
        var trimmed = reason?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > ReasonMaxLength
            ? (null, new PolicyError(PolicyErrorCode.CancellationReasonRequired, "reason", PolicyErrorCode.Messages.CancellationReasonRequired))
            : (trimmed, null);
    }

    public static string Reason(decimal oldValue, decimal newValue) =>
        $"Insured value changed from {Amount(oldValue)} to {Amount(newValue)}";

    private static string Iso(DateOnly date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static string Amount(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);
}
