using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>006 over HTTP: a policy's history after issue, endorsement and cancellation.</summary>
public sealed class GetPolicyTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    [Trait("Spec", "006:US1-AS1")]
    [Trait("Spec", "006:FR-001")]
    [Trait("Spec", "006:FR-003")]
    [Trait("Spec", "006:EC-001")]
    [Trait("Spec", "006:SC-001")]
    public async Task Opening_a_policy_shows_its_versions_movements_and_premium_in_force()
    {
        await _api.IssueP000001();
        Assert.Equal(HttpStatusCode.OK, (await _api.Endorse("P-000001",
            new { insuredValue = 300_000.00m, effectiveDate = "2027-07-15", agentName = "Ben Ruiz" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.Cancel("P-000001",
            new { effectiveDate = "2027-10-01", agentName = "Ben Ruiz", reason = "Business closed" })).StatusCode);
        var rows = _api.PolicyRows();

        var response = await _api.Get("/api/policies/%20p-000001%20");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("CANCELLED", policy.GetProperty("status").GetString());
        Assert.Equal("0.00", policy.GetProperty("premiumInForce").GetRawText());
        Assert.Equal(
            [(1, "2027-01-15", "200000.00", "420.00"), (2, "2027-07-15", "300000.00", "630.00")],
            policy.GetProperty("versions").EnumerateArray().Select(v => (
                v.GetProperty("number").GetInt32(),
                v.GetProperty("effectiveDate").GetString(),
                v.GetProperty("insuredValue").GetRawText(),
                v.GetProperty("breakdown").GetProperty("annualPremium").GetRawText())));
        Assert.Equal(
            [("ISSUE", "2027-01-15", "420.00"), ("ENDORSEMENT", "2027-07-15", "105.86"), ("CANCELLATION", "2027-10-01", "-182.96")],
            policy.GetProperty("movements").EnumerateArray().Select(m => (
                m.GetProperty("type").GetString(),
                m.GetProperty("effectiveDate").GetString(),
                m.GetProperty("amount").GetRawText())));
        Assert.Equal(
            [
                ("Ana Garcia", "Issued from quote Q-000001"),
                ("Ben Ruiz", "Insured value changed from 200,000.00 to 300,000.00"),
                ("Ben Ruiz", "Business closed"),
            ],
            policy.GetProperty("movements").EnumerateArray().Select(m => (
                m.GetProperty("recordedBy").GetString(),
                m.GetProperty("reason").GetString())));
        Assert.Equal(rows, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "006:US1-AS2")]
    [Trait("Spec", "006:FR-002")]
    public async Task An_unknown_policy_gives_404_POLICY_NOT_FOUND()
    {
        var response = await _api.Get("/api/policies/P-999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var error = (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("errors")[0];
        Assert.Equal("POLICY_NOT_FOUND", error.GetProperty("code").GetString());
        Assert.Equal("No policy has this number.", error.GetProperty("message").GetString());
    }

    [Fact]
    [Trait("Spec", "007:FR-005")]
    [Trait("Spec", "007:EC-003")]
    public async Task After_its_term_end_date_an_uncancelled_policy_is_expired()
    {
        await _api.IssueP000001();
        _api.SetToday(2028, 1, 15);

        var policy = await (await _api.Get("/api/policies/P-000001")).Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal("EXPIRED", policy.GetProperty("status").GetString());
        Assert.Equal("0.00", policy.GetProperty("premiumInForce").GetRawText());
    }
}
