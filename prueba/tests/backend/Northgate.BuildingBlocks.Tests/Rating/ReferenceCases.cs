using System.Text.Json;
using Northgate.BuildingBlocks.Rating;

namespace Northgate.BuildingBlocks.Tests.Rating;

/// <summary>One row of tests/scenarios/rating-reference-cases.json.</summary>
public sealed record ReferenceCase(
    string Id,
    string Rule,
    string BusinessType,
    decimal InsuredValue,
    decimal BasePremium,
    decimal LargeValueLoading,
    decimal MinimumAdjustment,
    decimal AnnualPremium)
{
    public BusinessType Type =>
        RateTable.TryFindByCode(BusinessType, out var entry)
            ? entry.Type
            : throw new InvalidOperationException($"{Id}: unknown business type {BusinessType}");
}

/// <summary>Loads the shared rating dataset copied next to the test assembly.</summary>
public static class ReferenceCases
{
    private sealed record Dataset(IReadOnlyList<ReferenceCase> Cases);

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    private static readonly Lazy<Dictionary<string, ReferenceCase>> _byId = new(Load);

    public static ReferenceCase Get(string id) => _byId.Value[id];

    public static TheoryData<string> AllIds => new(_byId.Value.Keys);

    private static Dictionary<string, ReferenceCase> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "scenarios", "rating-reference-cases.json");
        var dataset = JsonSerializer.Deserialize<Dataset>(
            File.ReadAllText(path),
            _json)
            ?? throw new InvalidOperationException($"Empty dataset: {path}");
        return dataset.Cases.ToDictionary(c => c.Id);
    }
}
