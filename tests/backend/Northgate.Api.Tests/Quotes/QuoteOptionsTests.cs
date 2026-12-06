using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Quotes;

public class QuoteOptionsTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    private async Task<JsonElement> GetOptions()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri("/api/quote-options", UriKind.Relative), TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    [Fact]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-007")]
    public async Task FR006_today_and_the_start_date_window_come_from_the_business_calendar()
    {
        var options = await GetOptions();

        Assert.Equal("2026-12-05", options.GetProperty("today").GetString());
        Assert.Equal("2026-12-05", options.GetProperty("startDateMin").GetString());
        Assert.Equal("2027-02-03", options.GetProperty("startDateMax").GetString());
    }

    [Fact]
    [Trait("Spec", "FR-005")]
    public async Task FR005_insured_value_limits_are_listed_with_two_decimals()
    {
        var options = await GetOptions();

        Assert.Equal("10000.00", options.GetProperty("insuredValueMin").GetRawText());
        Assert.Equal("2000000.00", options.GetProperty("insuredValueMax").GetRawText());
    }

    [Fact]
    [Trait("Spec", "FR-007")]
    [Trait("Spec", "EC-010")]
    public async Task FR007_the_business_name_length_limit_is_listed()
    {
        var options = await GetOptions();

        Assert.Equal(200, options.GetProperty("businessNameMaxLength").GetInt32());
    }

    [Fact]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "RC-02")]
    [Trait("Spec", "RC-03")]
    public async Task FR002_the_rating_parameters_are_listed_so_the_quote_can_show_its_working()
    {
        var rating = (await GetOptions()).GetProperty("rating");

        Assert.Equal("500000.00", rating.GetProperty("largeValueThreshold").GetRawText());
        Assert.Equal(10m, rating.GetProperty("largeValueLoadingPercent").GetDecimal());
        Assert.Equal("150.00", rating.GetProperty("minimumPremium").GetRawText());
    }

    [Fact]
    [Trait("Spec", "FR-004")]
    public async Task FR004_the_four_business_types_are_listed_with_their_rates()
    {
        var options = await GetOptions();

        var types = options.GetProperty("businessTypes").EnumerateArray()
            .Select(t => $"{t.GetProperty("code").GetString()}|{t.GetProperty("name").GetString()}|{t.GetProperty("ratePerThousand").GetRawText()}")
            .ToArray();
        Assert.Equal(
            ["OFFICE|Office|1.20", "RETAIL_SHOP|Retail shop|2.10", "RESTAURANT|Restaurant|3.40", "WORKSHOP|Workshop|4.50"],
            types);
    }
}
