using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// NFR1 in one place (009): every premium movement of a policy taken through issue, endorsement
/// and cancellation records who, when and why, and none of them can be changed or deleted.
/// </summary>
public sealed class TraceabilityTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    /// <summary>
    /// P-000001: issued by Ana Garcia on 2027-01-04, endorsed to 300,000.00 by Ben Ruiz on
    /// 2027-07-15, then cancelled by Ana Garcia on 2027-08-01 (effective 2027-10-01) with
    /// "Business closed". Each is recorded on a different day, so each "when" is its own.
    /// </summary>
    private async Task WholeLife()
    {
        await _api.IssueP000001();
        Assert.Equal(HttpStatusCode.OK, (await _api.Endorse("P-000001",
            new { insuredValue = 300_000.00m, effectiveDate = "2027-07-15", agentName = "Ben Ruiz" })).StatusCode);
        _api.SetToday(2027, 8, 1);
        Assert.Equal(HttpStatusCode.OK, (await _api.Cancel("P-000001",
            new { effectiveDate = "2027-10-01", agentName = "Ana Garcia", reason = "Business closed" })).StatusCode);
    }

    /// <summary>
    /// Each movement as "TYPE|recordedBy|recordedAt|reason|amount|effectiveDate", from Policy
    /// history (006).
    /// </summary>
    private async Task<string[]> Movements()
    {
        var policy = await (await _api.Get("/api/policies/P-000001"))
            .Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return [.. policy.GetProperty("movements").EnumerateArray().Select(m =>
            $"{m.GetProperty("type").GetString()}|{m.GetProperty("recordedBy").GetString()}|" +
            $"{m.GetProperty("recordedAt").GetString()}|{m.GetProperty("reason").GetString()}|" +
            $"{m.GetProperty("amount").GetRawText()}|{m.GetProperty("effectiveDate").GetString()}")];
    }

    [Fact]
    [Trait("Spec", "009:US1-AS1")]
    [Trait("Spec", "009:US1-AS2")]
    [Trait("Spec", "009:FR-001")]
    [Trait("Spec", "009:FR-004")]
    [Trait("Spec", "009:SC-001")]
    public async Task US1_every_movement_says_who_when_and_why_in_the_order_recorded()
    {
        await WholeLife();

        var movements = await Movements();

        Assert.Equal(
            [
                "ISSUE|Ana Garcia|2027-01-04T09:00:00+00:00|Issued from quote Q-000001",
                "ENDORSEMENT|Ben Ruiz|2027-07-15T09:00:00+00:00|Insured value changed from 200,000.00 to 300,000.00",
                "CANCELLATION|Ana Garcia|2027-08-01T09:00:00+00:00|Business closed",
            ],
            movements.Select(m => string.Join('|', m.Split('|')[..4])));
        Assert.All(movements, m => Assert.DoesNotContain("||", m, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Spec", "009:EC-001")]
    public async Task EC001_movements_either_side_of_midnight_keep_their_exact_moments_and_madrid_dates()
    {
        // 00:01 on 5 January in Madrid is still 4 January in UTC: the business date is Madrid's.
        _api.SetToday(2027, 1, 4);
        await _api.CreateQuote();
        _api.SetNow(new DateTimeOffset(2027, 1, 5, 0, 1, 0, TimeSpan.FromHours(1)));
        Assert.Equal(HttpStatusCode.Created, (await _api.Issue(new { quoteReference = "Q-000001", agentName = "Ana Garcia" })).StatusCode);
        _api.SetNow(new DateTimeOffset(2027, 1, 5, 23, 59, 0, TimeSpan.FromHours(1)));
        Assert.Equal(HttpStatusCode.OK, (await _api.Endorse("P-000001",
            new { insuredValue = 300_000.00m, effectiveDate = "2027-01-15", agentName = "Ben Ruiz" })).StatusCode);

        var movements = await Movements();
        var policy = await (await _api.Get("/api/policies/P-000001"))
            .Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal("2027-01-04T23:01:00+00:00", movements[0].Split('|')[2]);
        Assert.Equal("2027-01-05T22:59:00+00:00", movements[1].Split('|')[2]);
        Assert.Equal("2027-01-05", policy.GetProperty("issuedOn").GetString());
        Assert.Equal(
            ["2027-01-05", "2027-01-05"],
            policy.GetProperty("movements").EnumerateArray().Select(m => m.GetProperty("recordedOn").GetString()));
    }

    [Theory]
    [Trait("Spec", "009:US3-AS1")]
    [Trait("Spec", "009:FR-003")]
    [Trait("Spec", "009:SC-002")]
    [InlineData("UPDATE PremiumMovements SET Reason = 'edited' WHERE Type = 'ISSUE'")]
    [InlineData("UPDATE PremiumMovements SET RecordedBy = 'Someone' WHERE Type = 'ENDORSEMENT'")]
    [InlineData("UPDATE PremiumMovements SET Amount = 0 WHERE Type = 'CANCELLATION'")]
    [InlineData("DELETE FROM PremiumMovements WHERE Type = 'ISSUE'")]
    [InlineData("DELETE FROM PremiumMovements WHERE Type = 'ENDORSEMENT'")]
    [InlineData("DELETE FROM PremiumMovements WHERE Type = 'CANCELLATION'")]
    public async Task US3_a_recorded_movement_cannot_be_changed_or_deleted(string sql)
    {
        await WholeLife();
        var before = await Movements();

        var error = Assert.Throws<SqliteException>(() => _api.Execute(sql));

        Assert.Contains("PremiumMovements are append-only", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, await Movements());
    }
}
