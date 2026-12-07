using System.Text.Json;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;
using Northgate.Policy.Domain;

namespace Northgate.Policy.Tests.Domain;

/// <summary>One row of tests/scenarios/r02-issue-cases.json.</summary>
public sealed record IssueCase(
    string Id,
    string Rule,
    DateOnly Today,
    DateOnly ValidUntil,
    DateOnly StartDate,
    DateOnly TermEndDate,
    string? AgentName,
    IReadOnlyList<string> Errors,
    string? RecordedBy)
{
    /// <summary>Corner Books, Retail shop, 200,000.00, premium 420.00, as Q-000001.</summary>
    public IssuableQuote Quote => new(
        "Q-000001",
        "Corner Books",
        BusinessType.RetailShop,
        200_000.00m,
        StartDate,
        TermEndDate,
        new PremiumBreakdown(420.00m, 0.00m, 0.00m, 420.00m),
        ValidUntil,
        QuoteReviewState.NotNeeded);

    /// <summary>10:00 on "today" in Madrid, as an instant.</summary>
    public DateTimeOffset Now => IssueCases.AtTenInMadrid(Today);
}

/// <summary>Loads the issue dataset copied next to the test assembly.</summary>
public static class IssueCases
{
    private sealed record Dataset(IReadOnlyList<IssueCase> Cases);

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    private static readonly Lazy<Dictionary<string, IssueCase>> _byId = new(Load);

    public static IssueCase Get(string id) => _byId.Value[id];

    public static TheoryData<string> AllIds => new(_byId.Value.Keys);

    /// <summary>The business calendar of the default business time zone, Europe/Madrid.</summary>
    public static BusinessCalendar Calendar { get; } = new(TimeProvider.System, new BusinessCalendarOptions());

    public static DateTimeOffset AtTenInMadrid(DateOnly day)
    {
        var madrid = TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        var local = day.ToDateTime(new TimeOnly(10, 0));
        return new DateTimeOffset(local, madrid.GetUtcOffset(local));
    }

    private static Dictionary<string, IssueCase> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "scenarios", "r02-issue-cases.json");
        var dataset = JsonSerializer.Deserialize<Dataset>(File.ReadAllText(path), _json)
            ?? throw new InvalidOperationException("r02-issue-cases.json is empty.");
        return dataset.Cases.ToDictionary(c => c.Id, StringComparer.Ordinal);
    }
}
