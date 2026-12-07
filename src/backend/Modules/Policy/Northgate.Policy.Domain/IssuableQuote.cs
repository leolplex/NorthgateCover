using Northgate.BuildingBlocks.Rating;

namespace Northgate.Policy.Domain;

/// <summary>
/// The parts of a saved quote that issuing reads, copied by the application layer from
/// Quoting's CreatedQuote (003 research P-01).
/// </summary>
public sealed record IssuableQuote(
    string Reference,
    string BusinessName,
    BusinessType BusinessType,
    decimal InsuredValue,
    DateOnly StartDate,
    DateOnly TermEndDate,
    PremiumBreakdown Breakdown,
    DateOnly ValidUntil);
