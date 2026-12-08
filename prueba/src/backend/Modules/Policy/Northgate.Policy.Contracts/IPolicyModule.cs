using Northgate.Quoting.Contracts;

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
    /// The quote with its issue status (003 FR-015, research P-03); a null quote when none has
    /// the reference. The reference is trimmed and matched ignoring case (EC-006).
    /// </summary>
    Task<QuoteToIssueResult> FindQuoteToIssueAsync(string? reference, CancellationToken cancellationToken);

    /// <summary>
    /// Issues a policy from a saved quote (003 FR-001..FR-019), or reports every field error
    /// plus the first quote error (EC-012).
    /// </summary>
    Task<IssuePolicyResult> IssuePolicyAsync(IssuePolicy request, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the insured value of a policy from an effective date (004): version N+1 and one
    /// prorated ENDORSEMENT movement; or every field error, else the first rule error.
    /// </summary>
    Task<EndorsePolicyResult> EndorsePolicyAsync(EndorsePolicy request, CancellationToken cancellationToken);

    /// <summary>
    /// Cancels a policy from an effective date (005): one CANCELLATION movement refunding the
    /// days remaining; or every field error, else the first rule error.
    /// </summary>
    Task<EndorsePolicyResult> CancelPolicyAsync(CancelPolicy request, CancellationToken cancellationToken);

    /// <summary>
    /// The policy with its versions, movements and premium in force (006), or null when no
    /// policy has the number. Read-only.
    /// </summary>
    Task<IssuedPolicy?> GetPolicyAsync(string? policyNumber, CancellationToken cancellationToken);

    /// <summary>
    /// Policies matching a number (exact) or a business name (contains), optionally of one status
    /// as of today, one page at a time, newest first (007). Read-only.
    /// </summary>
    Task<PolicySearchResult> SearchPoliciesAsync(PolicySearch request, CancellationToken cancellationToken);

    /// <summary>
    /// Quotes matching a reference (exact) or a business name (contains), one page at a time,
    /// newest first, as <c>IQuotingModule.SearchQuotesAsync</c> finds them; each with its issue
    /// status and policy number as <see cref="FindQuoteToIssueAsync"/> gives them (011:FR-009).
    /// Read-only.
    /// </summary>
    Task<QuoteSearchItemResult> SearchQuotesAsync(QuoteSearch request, CancellationToken cancellationToken);
}
