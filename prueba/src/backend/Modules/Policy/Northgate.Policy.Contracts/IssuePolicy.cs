using Northgate.BuildingBlocks.Rating;

namespace Northgate.Policy.Contracts;

/// <summary>Limits the issue form needs (003 FR-010).</summary>
public sealed record PolicyOptions(int AgentNameMaxLength);

/// <summary>
/// A request to issue. Either field may be missing; missing values come back as coded errors,
/// not exceptions.
/// </summary>
public sealed record IssuePolicy(string? QuoteReference, string? AgentName);

/// <summary>An issued policy. Amounts carry exactly 2 decimals.</summary>
public sealed record IssuedPolicy(
    string PolicyNumber,
    string QuoteReference,
    string BusinessName,
    BusinessType BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly TermEndDate,
    PolicyStatus Status,
    decimal PremiumInForce,
    DateOnly IssuedOn,
    IReadOnlyList<PolicyVersionView> Versions,
    IReadOnlyList<PremiumMovementView> Movements);

/// <summary>The cover from a date.</summary>
public sealed record PolicyVersionView(int Number, DateOnly EffectiveDate, decimal InsuredValue, PremiumBreakdown Breakdown);

/// <summary>
/// One premium change, with who, when and why. RecordedOn is the business date (Europe/Madrid)
/// of RecordedAt, so the browser never converts the instant (009:FR-004, EC-001).
/// </summary>
public sealed record PremiumMovementView(
    PremiumMovementType Type,
    DateOnly EffectiveDate,
    decimal Amount,
    string RecordedBy,
    DateTimeOffset RecordedAt,
    DateOnly RecordedOn,
    string Reason);

/// <summary>Which kind of failure; a host maps it to a status without reading codes (003 P-09).</summary>
public enum IssueFailure
{
    /// <summary>At least one field error (reference or agent name), with any quote error.</summary>
    Invalid,

    /// <summary>No quote has the reference.</summary>
    QuoteNotFound,

    /// <summary>A policy already exists for the quote.</summary>
    AlreadyIssued,

    /// <summary>The quote has expired or its start date has passed.</summary>
    NotIssuable,
}

/// <summary>Exactly one of: the issued policy, or a failure with at least one error.</summary>
public sealed record IssuePolicyResult
{
    private IssuePolicyResult(IssuedPolicy? policy, IssueFailure? failure, IReadOnlyList<PolicyError> errors)
    {
        Policy = policy;
        Failure = failure;
        Errors = errors;
    }

    public IssuedPolicy? Policy { get; }

    public IssueFailure? Failure { get; }

    public IReadOnlyList<PolicyError> Errors { get; }

    public static IssuePolicyResult Issued(IssuedPolicy policy) =>
        new(policy ?? throw new ArgumentNullException(nameof(policy)), null, []);

    public static IssuePolicyResult Rejected(IssueFailure failure, IReadOnlyList<PolicyError> errors) =>
        errors is { Count: > 0 }
            ? new(null, failure, errors)
            : throw new ArgumentException("A rejection needs at least one error.", nameof(errors));
}
