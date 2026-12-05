using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Quotes;

/// <summary>
/// A request that straddles midnight in the business time zone uses one "today" for both the
/// start-date window and the creation date (FR-006, EC-008).
/// </summary>
public class CreateQuoteMidnightTests
{
    [Fact]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-008")]
    public async Task FR006_EC008_request_straddling_midnight_uses_one_business_day()
    {
        using var factory = new NorthgateApiFactory();
        // 23:59:59.999 in Madrid; every clock read moves time on by 1 ms, so a second read
        // within the same request falls on the next business day.
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 5, 23, 59, 59, 999, TimeSpan.FromHours(1)));
        factory.Clock.AutoAdvanceAmount = TimeSpan.FromMilliseconds(1);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Corner Books", businessType = "RETAIL_SHOP", insuredValue = 200_000.00m, startDate = "2026-12-05" },
            TestContext.Current.CancellationToken);
        var quote = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("2026-12-05", quote.GetProperty("startDate").GetString());
        Assert.Equal("2026-12-05", quote.GetProperty("createdOn").GetString());
        Assert.Equal("2027-01-04", quote.GetProperty("validUntil").GetString());
    }

    [Fact]
    [Trait("Spec", "EC-008")]
    [Trait("Spec", "FR-009")]
    public async Task EC008_FR009_just_after_local_midnight_the_quote_is_dated_the_Madrid_day_not_the_UTC_day()
    {
        using var factory = new NorthgateApiFactory();
        // 23:30 UTC on 5 December is 00:30 on 6 December in Madrid.
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 5, 23, 30, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var rejected = await client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Corner Books", businessType = "RETAIL_SHOP", insuredValue = 200_000.00m, startDate = "2026-12-05" },
            TestContext.Current.CancellationToken);
        var created = await client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Corner Books", businessType = "RETAIL_SHOP", insuredValue = 200_000.00m, startDate = "2026-12-06" },
            TestContext.Current.CancellationToken);
        var quote = await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("2026-12-06", quote.GetProperty("createdOn").GetString());
        Assert.Equal("2027-01-05", quote.GetProperty("validUntil").GetString());
    }

    [Fact]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-008")]
    public async Task FR006_EC008_options_at_midnight_give_today_and_the_window_from_one_business_day()
    {
        using var factory = new NorthgateApiFactory();
        factory.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 5, 23, 59, 59, 999, TimeSpan.FromHours(1)));
        factory.Clock.AutoAdvanceAmount = TimeSpan.FromMilliseconds(1);
        using var client = factory.CreateClient();

        var options = await client.GetFromJsonAsync<JsonElement>(
            new Uri("/api/quote-options", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(options.GetProperty("today").GetString(), options.GetProperty("startDateMin").GetString());
    }
}
