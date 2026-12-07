using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// One quote, ten issue requests at once: exactly one policy (003 FR-004, SC-002). The host runs
/// on a database file with a connection per request, so the requests race as in production and
/// the unique index on the quote reference decides (research P-04).
/// </summary>
public sealed class ConcurrentIssueTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"northgate-race-{Guid.NewGuid():N}.db");
    private readonly NorthgateApiFactory _factory;
    private readonly HttpClient _client;

    public ConcurrentIssueTests()
    {
        _factory = NorthgateApiFactory.OnFile(_path);
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }

    private long Count(string table)
    {
        using var command = _factory.Connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table}";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    [Fact]
    [Trait("Spec", "003:FR-004")]
    [Trait("Spec", "003:US2-AS4")]
    [Trait("Spec", "003:SC-002")]
    public async Task Ten_concurrent_issues_of_one_quote_make_exactly_one_policy()
    {
        var token = TestContext.Current.CancellationToken;
        var created = await _client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Corner Books", businessType = "RETAIL_SHOP", insuredValue = 200_000.00m, startDate = "2027-01-15" },
            token);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var responses = await Task.WhenAll(Enumerable.Range(1, 10).Select(agent => _client.PostAsJsonAsync(
            new Uri("/api/policies", UriKind.Relative),
            new { quoteReference = "Q-000001", agentName = $"Agent {agent}" },
            token)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var refusals = responses.Where(response => response.StatusCode != HttpStatusCode.Created).ToList();
        Assert.Equal(9, refusals.Count);
        Assert.All(refusals, response => Assert.Equal(HttpStatusCode.Conflict, response.StatusCode));
        foreach (var refusal in refusals)
        {
            var problem = await refusal.Content.ReadFromJsonAsync<JsonElement>(token);
            var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
            Assert.Equal("QUOTE_ALREADY_ISSUED", error.GetProperty("code").GetString());
            Assert.Equal("Quote Q-000001 has already been issued as policy P-000001.", error.GetProperty("message").GetString());
        }
        Assert.Equal(1, Count("Policies"));
        Assert.Equal(1, Count("PolicyVersions"));
        Assert.Equal(1, Count("PremiumMovements"));
    }
}
