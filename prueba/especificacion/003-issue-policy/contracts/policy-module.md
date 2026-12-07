# Contract: Policy module (in-process)

How code outside the Policy module uses it (constitution Principle IX, 002 AR-1), and the one
operation Quoting adds for it. Hosts and other modules see only these types, plus
`PolicyModuleRegistration`.

## Quoting.Contracts: addition

```csharp
public interface IQuotingModule
{
    QuoteOptions GetQuoteOptions();                                               // unchanged
    Task<CreateQuoteResult> CreateQuoteAsync(CreateQuote request, CancellationToken ct); // unchanged

    /// The saved quote, or null. The reference is trimmed and matched ignoring case;
    /// text not in the form Q-<digits> finds nothing (003 EC-006). Read-only.
    Task<CreatedQuote?> FindQuoteAsync(string? reference, CancellationToken ct);
}
```

`CreatedQuote` is the existing record (reference, business name and type, insured value, start
and term end dates, breakdown, created on, valid until).

## Policy.Contracts

```csharp
public interface IPolicyModule
{
    /// Limits the issue form needs (agent name length).
    PolicyOptions GetPolicyOptions();

    /// The quote with its issue status (research P-03); NotFound when no quote matches.
    Task<QuoteToIssueResult> FindQuoteToIssueAsync(string? reference, CancellationToken ct);

    /// Issues a policy from a quote (FR-001..FR-019). Reads the business clock once.
    Task<IssuePolicyResult> IssuePolicyAsync(IssuePolicy request, CancellationToken ct);
}

public sealed record PolicyOptions(int AgentNameMaxLength);

public sealed record IssuePolicy(string? QuoteReference, string? AgentName);

public enum QuoteIssueStatus { Valid, Expired, Issued }

public sealed record QuoteToIssue(
    CreatedQuote Quote,              // from Quoting.Contracts
    QuoteIssueStatus Status,
    string? PolicyNumber,            // when Issued
    PolicyError? BlockedBy);         // the error an issue attempt would get now, or null

public sealed record QuoteToIssueResult(QuoteToIssue? Quote);   // null: not found

public enum PolicyStatus { Active }  // R04 adds Cancelled, R06 Expired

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

public sealed record PolicyVersionView(int Number, DateOnly EffectiveDate, decimal InsuredValue, PremiumBreakdown Breakdown);

public enum PremiumMovementType { Issue }   // R03 Endorsement, R04 Cancellation

public sealed record PremiumMovementView(
    PremiumMovementType Type, DateOnly EffectiveDate, decimal Amount,
    string RecordedBy, DateTimeOffset RecordedAt, string Reason);

/// Which kind of failure; the host maps it to an HTTP status without reading codes (P-09).
public enum IssueFailure { Invalid, QuoteNotFound, AlreadyIssued, NotIssuable }

/// Exactly one of: the issued policy, or a failure with at least one error.
public sealed record IssuePolicyResult
{
    public IssuedPolicy? Policy { get; }
    public IssueFailure? Failure { get; }
    public IReadOnlyList<PolicyError> Errors { get; }
    public static IssuePolicyResult Issued(IssuedPolicy policy);
    public static IssuePolicyResult Rejected(IssueFailure failure, IReadOnlyList<PolicyError> errors);
}

public sealed record PolicyError(string Code, string? Field, string Message);
public static class PolicyErrorCode { /* codes + Messages, from contracts/error-codes.md */ }
```

Amounts carry exactly 2 decimals. `BusinessType` and `PremiumBreakdown` are the building-block
types already allowed in contracts (002 AR-4 allow-list), so AR-4 needs no change.

## Registration (Policy.Infrastructure)

```csharp
public static class PolicyModuleRegistration
{
    /// Needs TimeProvider and IQuotingModule (AddQuotingModule first). Registers IPolicyModule,
    /// the business calendar (TryAdd) and PolicyDbContext on connection string Northgate.
    public static IServiceCollection AddPolicyModule(this IServiceCollection services, IConfiguration configuration);

    /// Applies Policy's migrations (own history table, append-only triggers, unique index).
    public static void MigratePolicyDatabase(this IServiceProvider services);
}
```

## Allowed dependencies (checked by 002 AR-1..AR-5)

```text
Northgate.Api ──► Policy.Contracts, Policy.Infrastructure (registration only)
              ──► Quoting.Contracts, Quoting.Infrastructure (registration only)
Policy.Application ──► Quoting.Contracts        (AR-5: contracts only)
Policy.Domain ──► BuildingBlocks                 (AR-2: pure)
```
