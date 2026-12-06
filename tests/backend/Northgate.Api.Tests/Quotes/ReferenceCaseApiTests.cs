using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Northgate.Api.Tests.Infrastructure;
using Northgate.BuildingBlocks.Tests.Rating;

namespace Northgate.Api.Tests.Quotes;

/// <summary>Every rating reference case, end to end through POST /api/quotes (SC-001).</summary>
public class ReferenceCaseApiTests(NorthgateApiFactory factory) : IClassFixture<NorthgateApiFactory>
{
    [Theory]
    [Trait("Spec", "SC-001")]
    [Trait("Spec", "FR-002")]
    [Trait("Spec", "FR-003")]
    [MemberData(nameof(ReferenceCases.AllIds), MemberType = typeof(ReferenceCases))]
    public async Task SC001_FR002_FR003_reference_case_is_priced_to_the_cent_through_the_api(string rcId)
    {
        var rc = ReferenceCases.Get(rcId);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = rc.Id, businessType = rc.BusinessType, insuredValue = rc.InsuredValue, startDate = "2026-12-05" },
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var breakdown = (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken))
            .GetProperty("breakdown");
        Assert.Equal(rc.BasePremium, breakdown.GetProperty("basePremium").GetDecimal());
        Assert.Equal(rc.LargeValueLoading, breakdown.GetProperty("largeValueLoading").GetDecimal());
        Assert.Equal(rc.MinimumAdjustment, breakdown.GetProperty("minimumAdjustment").GetDecimal());
        Assert.Equal(rc.AnnualPremium, breakdown.GetProperty("annualPremium").GetDecimal());
    }
}
