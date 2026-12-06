using System.Diagnostics.CodeAnalysis;

namespace Northgate.BuildingBlocks.Rating;

/// <summary>One row of the rate table: the stable code, display name and rate per 1,000.</summary>
public sealed record BusinessTypeRate(BusinessType Type, string Code, string Name, decimal RatePerThousand);

/// <summary>
/// The single definition of the business types and their rates (spec Rating Rules, FR-004).
/// Rates are fixed for R01.
/// </summary>
public static class RateTable
{
    public static IReadOnlyList<BusinessTypeRate> All { get; } =
    [
        new(BusinessType.Office, "OFFICE", "Office", 1.20m),
        new(BusinessType.RetailShop, "RETAIL_SHOP", "Retail shop", 2.10m),
        new(BusinessType.Restaurant, "RESTAURANT", "Restaurant", 3.40m),
        new(BusinessType.Workshop, "WORKSHOP", "Workshop", 4.50m),
    ];

    public static BusinessTypeRate For(BusinessType type) =>
        All.FirstOrDefault(entry => entry.Type == type)
        ?? throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown business type.");

    /// <summary>Finds a type by its exact, case-sensitive code (e.g. RETAIL_SHOP).</summary>
    public static bool TryFindByCode(string code, [NotNullWhen(true)] out BusinessTypeRate? entry)
    {
        entry = All.FirstOrDefault(candidate => string.Equals(candidate.Code, code, StringComparison.Ordinal));
        return entry is not null;
    }
}
