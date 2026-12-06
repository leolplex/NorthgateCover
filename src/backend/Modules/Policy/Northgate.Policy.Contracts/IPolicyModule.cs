namespace Northgate.Policy.Contracts;

/// <summary>
/// The only way code outside the Policy module uses it (constitution Principle IX, 002 AR-1;
/// 003 contracts/policy-module.md). Each operation reads the business clock once.
/// </summary>
public interface IPolicyModule
{
    /// <summary>Limits the issue form needs.</summary>
    PolicyOptions GetPolicyOptions();

    /// <summary>
    /// Issues a policy from a saved quote (003 FR-001..FR-019), or reports every field error
    /// plus the first quote error (EC-012).
    /// </summary>
    Task<IssuePolicyResult> IssuePolicyAsync(IssuePolicy request, CancellationToken cancellationToken);
}
