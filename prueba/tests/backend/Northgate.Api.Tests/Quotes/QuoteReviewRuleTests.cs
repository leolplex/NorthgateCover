using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Quotes;

/// <summary>
/// 008 US1: a quote at or above the review threshold needs review, says why, and keeps that
/// decision; the threshold is a setting (today is 2026-12-05).
/// </summary>
public class QuoteReviewRuleTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    internal static async Task<JsonElement> CreateQuote(NorthgateApiFactory host, decimal insuredValue)
    {
        using var client = host.CreateClient();
        var response = await client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Big Office", businessType = "OFFICE", insuredValue, startDate = "2026-12-05" },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static string Review(JsonElement quote) => quote.GetProperty("review").GetRawText();

    private const string NotNeeded =
        """{"needed":false,"threshold":null,"decision":null,"reviewerName":null,"reviewedOn":null,"reason":null}""";

    private static string Needed(string threshold) =>
        $$"""{"needed":true,"threshold":{{threshold}},"decision":null,"reviewerName":null,"reviewedOn":null,"reason":null}""";

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US1-AS1")]
    [Trait("Spec", "008:FR-001")]
    [Trait("Spec", "008:FR-002")]
    public async Task US1AS1_a_quote_for_1200000_needs_review_and_says_the_threshold()
    {
        var quote = await CreateQuote(factory, 1_200_000.00m);

        Assert.Equal(Needed("1000000.00"), Review(quote));
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US1-AS2")]
    [Trait("Spec", "008:FR-001")]
    public async Task US1AS2_a_quote_for_999999_99_does_not_need_review()
    {
        var quote = await CreateQuote(factory, 999_999.99m);

        Assert.Equal(NotNeeded, Review(quote));
    }

    [Fact]
    [Trait("Spec", "008:FR-001")]
    public async Task FR001_the_need_is_saved_with_the_quote_and_found_again()
    {
        var created = await CreateQuote(factory, 1_000_000.00m);
        using var client = factory.CreateClient();

        var found = await client.GetFromJsonAsync<JsonElement>(
            new Uri($"/api/quotes/{created.GetProperty("reference").GetString()}", UriKind.Relative),
            TestContext.Current.CancellationToken);

        Assert.Equal(Needed("1000000.00"), Review(found.GetProperty("quote")));
    }

    [Fact]
    [Trait("Spec", "008:FR-002")]
    public async Task FR002_the_options_give_the_threshold_for_the_form()
    {
        using var client = factory.CreateClient();

        var options = await client.GetFromJsonAsync<JsonElement>(
            new Uri("/api/quote-options", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("1000000.00", options.GetProperty("reviewThreshold").GetRawText());
    }

    [Theory]
    [Trait("Spec", "008:FR-001")]
    [InlineData("UPDATE QuoteReviewRequirements SET Threshold = 1")]
    [InlineData("DELETE FROM QuoteReviewRequirements")]
    public async Task FR001_the_saved_need_never_changes(string sql)
    {
        // Its own host: the class fixture's database is shared with the other tests here.
        using var host = new NorthgateApiFactory();
        await CreateQuote(host, 1_500_000.00m);
        using var command = host.Connection.CreateCommand();
        command.CommandText = sql;

        var error = Assert.Throws<SqliteException>(() => command.ExecuteNonQuery());

        Assert.Contains("Quote review requirements are immutable", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Spec", "008:SC-002")]
    [Trait("Spec", "008:FR-006")]
    public async Task SC002_another_threshold_in_the_settings_changes_which_new_quotes_need_review()
    {
        using var host = new HalfMillionThresholdFactory();
        using var client = host.CreateClient();

        var options = await client.GetFromJsonAsync<JsonElement>(
            new Uri("/api/quote-options", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("500000.00", options.GetProperty("reviewThreshold").GetRawText());
        Assert.Equal(Needed("500000.00"), Review(await CreateQuote(host, 500_000.00m)));
        Assert.Equal(NotNeeded, Review(await CreateQuote(host, 499_999.99m)));
    }

    [Fact]
    [Trait("Spec", "008:FR-006")]
    public async Task FR006_after_a_restart_with_another_threshold_existing_quotes_keep_their_decision()
    {
        using var database = new SqliteConnection("DataSource=:memory:");
        database.Open();
        using (var before = NorthgateApiFactory.OnExistingDatabase(database))
        {
            await CreateQuote(before, 1_200_000.00m);
            await CreateQuote(before, 600_000.00m);
        }

        using var restarted = NorthgateApiFactory.OnExistingDatabase(database);
        using var withHalfMillion = restarted.WithWebHostBuilder(b => b.UseSetting("Review:InsuredValueThreshold", "500000"));
        using var client = withHalfMillion.CreateClient();
        async Task<string> Found(string reference) => Review((await client.GetFromJsonAsync<JsonElement>(
            new Uri($"/api/quotes/{reference}", UriKind.Relative), TestContext.Current.CancellationToken)).GetProperty("quote"));

        Assert.Equal(Needed("1000000.00"), await Found("Q-000001"));
        Assert.Equal(NotNeeded, await Found("Q-000002"));
    }

    [Theory]
    [Trait("Spec", "008:FR-006")]
    [InlineData("0")]
    [InlineData("1000000.001")]
    public void FR006_an_invalid_threshold_stops_the_host_at_startup(string threshold)
    {
        using var host = new ThresholdFactory(threshold);

        var error = Assert.ThrowsAny<Exception>(() => host.CreateClient());

        Assert.Contains("Review:InsuredValueThreshold", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>The same host with Review:InsuredValueThreshold set in configuration.</summary>
    private class ThresholdFactory(string threshold) : NorthgateApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Review:InsuredValueThreshold", threshold);
        }
    }

    private sealed class HalfMillionThresholdFactory() : ThresholdFactory("500000");
}
