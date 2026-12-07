using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// User Story 1: an agent issues a policy from a valid quote and gets it back with the quote's
/// cover, term and premium, and the issue movement with who, when and why (003
/// contracts/openapi.yaml issuePolicy).
/// </summary>
public sealed class IssuePolicyAcceptanceTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    [Trait("Spec", "003:FR-007")]
    [Trait("Spec", "003:US1-AS1")]
    [Trait("Spec", "003:US1-AS2")]
    public async Task Issuing_a_valid_quote_returns_201_with_the_contracts_example()
    {
        var reference = await _api.CreateQuote();
        _api.SetToday(2026, 12, 10);

        var response = await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal(
            """
            {"policyNumber":"P-000001","quoteReference":"Q-000001","businessName":"Corner Books","businessType":"RETAIL_SHOP","insuredValue":200000.00,"startDate":"2027-01-15","termEndDate":"2028-01-14","status":"ACTIVE","premiumInForce":420.00,"issuedOn":"2026-12-10","versions":[{"number":1,"effectiveDate":"2027-01-15","insuredValue":200000.00,"breakdown":{"basePremium":420.00,"largeValueLoading":0.00,"minimumAdjustment":0.00,"annualPremium":420.00}}],"movements":[{"type":"ISSUE","effectiveDate":"2027-01-15","amount":420.00,"recordedBy":"Ana Garcia","recordedAt":"2026-12-10T09:00:00+00:00","recordedOn":"2026-12-10","reason":"Issued from quote Q-000001"}]}
            """,
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(3, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:US1-AS4")]
    public async Task A_quote_with_a_large_value_loading_issues_at_its_premium_and_breakdown()
    {
        // 001 RC-06: Workshop, 500,000.01 → 2,250.00 + 225.00 = 2,475.00.
        var reference = await _api.CreateQuote("WORKSHOP", 500_000.01m);

        var response = await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("2475.00", policy.GetProperty("premiumInForce").GetRawText());
        Assert.Equal(
            """{"basePremium":2250.00,"largeValueLoading":225.00,"minimumAdjustment":0.00,"annualPremium":2475.00}""",
            policy.GetProperty("versions")[0].GetProperty("breakdown").GetRawText());
        Assert.Equal("2475.00", policy.GetProperty("movements")[0].GetProperty("amount").GetRawText());
    }
}
