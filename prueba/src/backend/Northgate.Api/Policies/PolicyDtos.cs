using Northgate.Api.Quotes;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Contracts;

namespace Northgate.Api.Policies;

/// <summary>
/// Request body for POST /api/policies. Both fields are nullable so a missing value becomes a
/// coded error, not a binding failure (003 contracts/openapi.yaml IssuePolicyRequest).
/// </summary>
public sealed record IssuePolicyRequestDto(string? QuoteReference, string? AgentName);

/// <summary>The body of POST /api/policies/{policyNumber}/endorsements (004 contracts/openapi.yaml).</summary>
/// <summary>The body of POST /api/policies/{policyNumber}/cancellation (005 contracts/openapi.yaml).</summary>
public sealed record CancelPolicyRequestDto(string? EffectiveDate, string? AgentName, string? Reason);

/// <summary>The body of POST /api/policies/{policyNumber}/endorsements (004 contracts/openapi.yaml).</summary>
public sealed record EndorsePolicyRequestDto(decimal? InsuredValue, string? EffectiveDate, string? AgentName);

/// <summary>The cover from a date (contracts/openapi.yaml PolicyVersion).</summary>
public sealed record PolicyVersionDto(int Number, DateOnly EffectiveDate, decimal InsuredValue, PremiumBreakdownDto Breakdown);

/// <summary>One premium change with who, when and why (contracts/openapi.yaml PremiumMovement).</summary>
public sealed record PremiumMovementDto(
    PremiumMovementType Type,
    DateOnly EffectiveDate,
    decimal Amount,
    string RecordedBy,
    DateTimeOffset RecordedAt,
    DateOnly RecordedOn,
    string Reason);

/// <summary>An issued policy (contracts/openapi.yaml Policy). Status and types are upper-case codes.</summary>
public sealed record PolicyDto(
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
    IReadOnlyList<PolicyVersionDto> Versions,
    IReadOnlyList<PremiumMovementDto> Movements)
{
    // The module's amounts already carry 2 decimals; instants are UTC.
    public static PolicyDto From(IssuedPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return new PolicyDto(
            policy.PolicyNumber,
            policy.QuoteReference,
            policy.BusinessName,
            policy.BusinessType,
            policy.InsuredValue,
            policy.StartDate,
            policy.TermEndDate,
            policy.Status,
            policy.PremiumInForce,
            policy.IssuedOn,
            [.. policy.Versions.Select(version => new PolicyVersionDto(
                version.Number,
                version.EffectiveDate,
                version.InsuredValue,
                new PremiumBreakdownDto(
                    version.Breakdown.BasePremium,
                    version.Breakdown.LargeValueLoading,
                    version.Breakdown.MinimumAdjustment,
                    version.Breakdown.AnnualPremium)))],
            [.. policy.Movements.Select(movement => new PremiumMovementDto(
                movement.Type,
                movement.EffectiveDate,
                movement.Amount,
                movement.RecordedBy,
                movement.RecordedAt.ToUniversalTime(),
                movement.RecordedOn,
                movement.Reason))]);
    }
}

/// <summary>One policy in a search page (007).</summary>
public sealed record PolicySummaryDto(
    string PolicyNumber,
    string BusinessName,
    PolicyStatus Status,
    DateOnly StartDate,
    DateOnly TermEndDate,
    decimal PremiumInForce);

/// <summary>A search page (007): matches, newest first, and the totals.</summary>
public sealed record PolicySearchPageDto(
    IReadOnlyList<PolicySummaryDto> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages)
{
    public static PolicySearchPageDto From(PolicySearchPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new(
            page.Items.Select(p => new PolicySummaryDto(p.PolicyNumber, p.BusinessName, p.Status, p.StartDate, p.TermEndDate, p.PremiumInForce)).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalItems,
            page.TotalPages);
    }
}
