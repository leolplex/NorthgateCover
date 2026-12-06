using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Northgate.BuildingBlocks.Calendar;
using Northgate.BuildingBlocks.Rating;

namespace Northgate.Api.Tests.Infrastructure;

public class HostTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    [Fact]
    [Trait("Spec", "FR-001")]
    public async Task FR001_the_host_serves_its_OpenAPI_document()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [Trait("Spec", "FR-004")]
    [InlineData(BusinessType.Office, "\"OFFICE\"")]
    [InlineData(BusinessType.RetailShop, "\"RETAIL_SHOP\"")]
    public void FR004_business_types_serialize_as_their_codes(BusinessType type, string json)
    {
        var options = factory.Services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;

        Assert.Equal(json, JsonSerializer.Serialize(type, options));
    }

    [Fact]
    [Trait("Spec", "FR-006")]
    [Trait("Spec", "EC-008")]
    public void FR006_the_business_calendar_reads_the_injected_clock()
    {
        var calendar = factory.Services.GetRequiredService<BusinessCalendar>();

        Assert.Equal(new DateOnly(2026, 12, 5), calendar.Today);
    }
}
