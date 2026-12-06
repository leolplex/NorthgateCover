using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Api.Tests.Infrastructure;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Api.Tests.Quotes;

/// <summary>User Story 1 acceptance scenarios through the HTTP API (today is 2026-12-05).</summary>
public partial class CreateQuoteAcceptanceTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(object body)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(new Uri("/api/quotes", UriKind.Relative), body, TestContext.Current.CancellationToken);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return (response.StatusCode, json);
    }

    private static object Request(string type = "RETAIL_SHOP", decimal value = 200_000.00m, string start = "2026-12-05", string name = "Corner Books") =>
        new { businessName = name, businessType = type, insuredValue = value, startDate = start };

    private static string Raw(JsonElement quote, string path)
    {
        var element = quote;
        foreach (var part in path.Split('.'))
        {
            element = element.GetProperty(part);
        }
        return element.ValueKind == JsonValueKind.String ? element.GetString()! : element.GetRawText();
    }

    private int CountQuotes()
    {
        using var scope = factory.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<QuotingDbContext>().Quotes.AsNoTracking().Count();
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^Q-\d{6,}$")]
    private static partial System.Text.RegularExpressions.Regex ReferencePattern();

    [Fact]
    [Trait("Spec", "US1-AS1")]
    [Trait("Spec", "FR-001")]
    [Trait("Spec", "FR-003")]
    [Trait("Spec", "FR-008")]
    public async Task US1AS1_FR001_FR008_Corner_Books_is_saved_priced_and_referenced()
    {
        var before = CountQuotes();

        var (status, quote) = await Post(Request());

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal(before + 1, CountQuotes());
        Assert.Equal("2027-12-04", Raw(quote, "termEndDate"));
        Assert.Matches(ReferencePattern(), Raw(quote, "reference"));
        Assert.Equal("Corner Books", Raw(quote, "businessName"));
        Assert.Equal("RETAIL_SHOP", Raw(quote, "businessType"));
        Assert.Equal("200000.00", Raw(quote, "insuredValue"));
        Assert.Equal("420.00", Raw(quote, "breakdown.basePremium"));
        Assert.Equal("0.00", Raw(quote, "breakdown.largeValueLoading"));
        Assert.Equal("0.00", Raw(quote, "breakdown.minimumAdjustment"));
        Assert.Equal("420.00", Raw(quote, "breakdown.annualPremium"));
        Assert.Equal("2026-12-05", Raw(quote, "createdOn"));
    }

    [Fact]
    [Trait("Spec", "FR-005")]
    [Trait("Spec", "FR-003")]
    public async Task FR005_FR003_trailing_zero_decimals_are_accepted_and_returned_with_two_decimals()
    {
        var (status, quote) = await Post(Request(value: 150_000.000m));

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal("150000.00", Raw(quote, "insuredValue"));
        Assert.Equal("315.00", Raw(quote, "breakdown.annualPremium"));
    }

    [Fact]
    [Trait("Spec", "US1-AS2")]
    [Trait("Spec", "RC-02")]
    public async Task US1AS2_a_600000_restaurant_gets_the_large_value_loading()
    {
        var (_, quote) = await Post(Request("RESTAURANT", 600_000.00m));

        Assert.Equal("2040.00", Raw(quote, "breakdown.basePremium"));
        Assert.Equal("204.00", Raw(quote, "breakdown.largeValueLoading"));
        Assert.Equal("2244.00", Raw(quote, "breakdown.annualPremium"));
    }

    [Fact]
    [Trait("Spec", "US1-AS3")]
    [Trait("Spec", "RC-03")]
    public async Task US1AS3_a_100000_office_gets_the_minimum_premium()
    {
        var (_, quote) = await Post(Request("OFFICE", 100_000.00m));

        Assert.Equal("30.00", Raw(quote, "breakdown.minimumAdjustment"));
        Assert.Equal("150.00", Raw(quote, "breakdown.annualPremium"));
    }

    [Fact]
    [Trait("Spec", "US1-AS4")]
    [Trait("Spec", "FR-009")]
    public async Task US1AS4_FR009_the_quote_is_valid_until_creation_plus_30_days()
    {
        var (_, quote) = await Post(Request());

        Assert.Equal("2027-01-04", Raw(quote, "validUntil"));
    }

    [Fact]
    [Trait("Spec", "US1-AS5")]
    [Trait("Spec", "FR-010")]
    public async Task US1AS5_FR010_the_term_runs_to_the_day_before_the_anniversary()
    {
        var (_, quote) = await Post(Request(start: "2027-01-15"));

        Assert.Equal("2027-01-15", Raw(quote, "startDate"));
        Assert.Equal("2028-01-14", Raw(quote, "termEndDate"));
    }

    [Fact]
    [Trait("Spec", "US1-AS6")]
    [Trait("Spec", "SC-002")]
    [Trait("Spec", "FR-008")]
    public async Task US1AS6_SC002_identical_inputs_give_identical_premiums_and_distinct_references()
    {
        var (_, first) = await Post(Request("WORKSHOP", 123_456.78m, name: "Agent A"));
        var (_, second) = await Post(Request("WORKSHOP", 123_456.78m, name: "Agent B"));

        Assert.Equal(Raw(first, "breakdown.annualPremium"), Raw(second, "breakdown.annualPremium"));
        Assert.NotEqual(Raw(first, "reference"), Raw(second, "reference"));
    }

    [Fact]
    [Trait("Spec", "FR-011")]
    public async Task FR011_an_invalid_request_is_rejected_with_every_violation_and_nothing_is_saved()
    {
        var before = CountQuotes();

        var (status, problem) = await Post(new { businessName = " ", businessType = "WAREHOUSE", insuredValue = 3_000_000.00m, startDate = "2026-12-04" });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(
            ["BUSINESS_NAME_REQUIRED", "BUSINESS_TYPE_UNKNOWN", "INSURED_VALUE_OUT_OF_RANGE", "START_DATE_OUT_OF_WINDOW"],
            problem.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("code").GetString()));
        Assert.Equal(before, CountQuotes());
    }
}
