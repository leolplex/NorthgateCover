using Northgate.BuildingBlocks.Rating;

namespace Northgate.Policy.Domain;

/// <summary>
/// The parts of a saved quote that issuing reads, copied by the application layer from
/// Quoting's CreatedQuote (003 research P-01), with its review state (008:FR-004).
/// </summary>
public sealed record IssuableQuote(
    string Reference,
    string BusinessName,
    BusinessType BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly TermEndDate,
    PremiumBreakdown Breakdown,
    DateOnly ValidUntil,
    QuoteReviewState Review = QuoteReviewState.NotNeeded);

/// <summary>Where a quote stands with review (008): issuing needs NotNeeded or Approved.</summary>
public enum QuoteReviewState
{
    NotNeeded,
    Pending,
    Approved,
    Declined,
}
