namespace Northgate.Policy.Contracts;

/// <summary>
/// A request to endorse (004 FR-001). Missing or malformed values come back as coded errors;
/// the effective date is text in yyyy-MM-dd.
/// </summary>
public sealed record EndorsePolicy(string? PolicyNumber, decimal? InsuredValue, string? EffectiveDate, string? AgentName);

/// <summary>
/// A request to cancel (005 FR-001); the effective date is text in yyyy-MM-dd, and the reason
/// says why, typed by the agent (009:FR-002).
/// </summary>
public sealed record CancelPolicy(string? PolicyNumber, string? EffectiveDate, string? AgentName, string? Reason);

/// <summary>
/// Which kind of failure of a change (endorsement or cancellation); a host maps it to a status
/// without reading codes.
/// </summary>
public enum EndorseFailure
{
    /// <summary>At least one field error (insured value, effective date, agent name).</summary>
    Invalid,
    /// <summary>No policy has the number.</summary>
    PolicyNotFound,
    /// <summary>A rule refused it: not active, date out of term or before the current version, no change.</summary>
    NotEndorsable,
    /// <summary>Another endorsement of the policy was saved first.</summary>
    ChangedConcurrently,
}

/// <summary>
/// The result of a change, endorsement or cancellation: exactly one of the changed policy, or
/// a failure with at least one error.
/// </summary>
public sealed record EndorsePolicyResult
{
    private EndorsePolicyResult(IssuedPolicy? policy, EndorseFailure? failure, IReadOnlyList<PolicyError> errors)
    {
        Policy = policy;
        Failure = failure;
        Errors = errors;
    }

    public IssuedPolicy? Policy { get; }

    public EndorseFailure? Failure { get; }

    public IReadOnlyList<PolicyError> Errors { get; }

    public static EndorsePolicyResult Endorsed(IssuedPolicy policy) =>
        new(policy ?? throw new ArgumentNullException(nameof(policy)), null, []);

    public static EndorsePolicyResult Rejected(EndorseFailure failure, IReadOnlyList<PolicyError> errors) =>
        errors is { Count: > 0 }
            ? new(null, failure, errors)
            : throw new ArgumentException("A rejection carries at least one error.", nameof(errors));
}
