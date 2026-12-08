using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Northgate.Api.Tests.Policies;

namespace Northgate.Api.Tests.Quotes;

/// <summary>
/// GET /api/quotes/{reference}: a quote with its issue status (003 FR-015, US3, EC-006,
/// contracts/openapi.yaml getQuoteToIssue).
/// </summary>
public sealed class QuoteLookupTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:US3-AS1")]
    public async Task A_valid_quote_returns_200_with_the_contracts_example()
    {
        await _api.CreateQuote();
        _api.SetToday(2026, 12, 10);

        var response = await _api.Get("/api/quotes/Q-000001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """
            {"quote":{"reference":"Q-000001","businessName":"Corner Books","businessType":"RETAIL_SHOP","insuredValue":200000.00,"startDate":"2027-01-15","termEndDate":"2028-01-14","breakdown":{"basePremium":420.00,"largeValueLoading":0.00,"minimumAdjustment":0.00,"annualPremium":420.00},"createdOn":"2026-12-05","validUntil":"2027-01-04","review":{"needed":false,"threshold":null,"decision":null,"reviewerName":null,"reviewedOn":null,"reason":null}},"status":"VALID","policyNumber":null,"blockedBy":null}
            """,
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [Trait("Spec", "003:EC-006")]
    [InlineData("/api/quotes/q-000001")]
    [InlineData("/api/quotes/%20Q-000001%20")]
    public async Task A_reference_is_trimmed_and_matched_ignoring_case(string path)
    {
        await _api.CreateQuote();

        var response = await _api.Get(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Q-000001", (await Json(response)).GetProperty("quote").GetProperty("reference").GetString());
    }

    [Theory]
    [Trait("Spec", "003:US3-AS4")]
    [Trait("Spec", "003:EC-006")]
    [InlineData("/api/quotes/Q-999999")]
    [InlineData("/api/quotes/ABC")]
    public async Task An_unknown_reference_is_404_quote_not_found_with_no_field(string path)
    {
        await _api.CreateQuote();

        var response = await _api.Get(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var error = Assert.Single((await Json(response)).GetProperty("errors").EnumerateArray());
        Assert.Equal("QUOTE_NOT_FOUND", error.GetProperty("code").GetString());
        Assert.Equal(JsonValueKind.Null, error.GetProperty("field").ValueKind);
        Assert.Equal("No quote has this reference.", error.GetProperty("message").GetString());
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:US3-AS3")]
    public async Task An_issued_quote_is_issued_with_its_policy_number()
    {
        await _api.CreateQuote();
        Assert.Equal(HttpStatusCode.Created, (await _api.Issue(new { quoteReference = "Q-000001", agentName = "Ana Garcia" })).StatusCode);
        _api.SetToday(2027, 3, 1);

        var found = await Json(await _api.Get("/api/quotes/Q-000001"));

        Assert.Equal("ISSUED", found.GetProperty("status").GetString());
        Assert.Equal("P-000001", found.GetProperty("policyNumber").GetString());
        Assert.Equal(
            """{"code":"QUOTE_ALREADY_ISSUED","field":"quoteReference","message":"Quote Q-000001 has already been issued as policy P-000001."}""",
            found.GetProperty("blockedBy").GetRawText());
    }

    [Fact]
    [Trait("Spec", "003:US3-AS2")]
    public async Task An_expired_quote_is_expired_and_blocked()
    {
        await _api.CreateQuote();
        _api.SetToday(2027, 1, 5);

        var found = await Json(await _api.Get("/api/quotes/Q-000001"));

        Assert.Equal("EXPIRED", found.GetProperty("status").GetString());
        Assert.Equal("QUOTE_EXPIRED", found.GetProperty("blockedBy").GetProperty("code").GetString());
    }

    [Fact]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "011:FR-009")]
    public async Task Get_without_a_reference_is_the_quote_search_since_011()
    {
        // R01 answered 405 here; 011 made this address the quote search (searchQuotes).
        await _api.CreateQuote();

        var response = await _api.Get("/api/quotes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = Assert.Single((await Json(response)).GetProperty("items").EnumerateArray());
        Assert.Equal("Q-000001", item.GetProperty("reference").GetString());
    }
}
