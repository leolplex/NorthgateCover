using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// A fresh host (clock at 2026-12-05T10:00 Madrid, empty database) and the calls the policy
/// tests make: create a quote, move the clock, issue, and count rows with plain SQL.
/// </summary>
public sealed class PolicyApi : IDisposable
{
    private readonly NorthgateApiFactory _factory = new();
    private readonly HttpClient _client;

    public PolicyApi()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    /// <summary>Creates a quote and returns its reference; starts 2027-01-15 unless given.</summary>
    public async Task<string> CreateQuote(string businessType = "RETAIL_SHOP", decimal insuredValue = 200_000.00m, string startDate = "2027-01-15")
    {
        var response = await _client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Corner Books", businessType, insuredValue, startDate },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var quote = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return quote.GetProperty("reference").GetString()!;
    }

    /// <summary>Moves the business clock to 10:00 Madrid on the given day.</summary>
    public void SetToday(int year, int month, int day) =>
        _factory.Clock.SetUtcNow(new DateTimeOffset(year, month, day, 10, 0, 0, TimeSpan.FromHours(1)));

    /// <summary>Moves the business clock to an exact instant, for the midnight edge (EC-001).</summary>
    public void SetNow(DateTimeOffset instant) => _factory.Clock.SetUtcNow(instant);

    public Task<HttpResponseMessage> Get(string path) =>
        _client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> Issue(object body) =>
        _client.PostAsJsonAsync(new Uri("/api/policies", UriKind.Relative), body, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> IssueRaw(string json) =>
        _client.PostAsync(
            new Uri("/api/policies", UriKind.Relative),
            new StringContent(json, Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

    /// <summary>Rows in Policies, PolicyVersions and PremiumMovements together (SC-006).</summary>
    public long PolicyRows()
    {
        using var command = _factory.Connection.CreateCommand();
        command.CommandText = "SELECT (SELECT COUNT(*) FROM Policies) + (SELECT COUNT(*) FROM PolicyVersions) + (SELECT COUNT(*) FROM PremiumMovements)";
        return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }
}
