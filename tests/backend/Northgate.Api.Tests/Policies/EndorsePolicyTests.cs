using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// 004 over HTTP on P-000001 (Retail shop, 200,000.00, term 2027-01-15 to 2028-01-14),
/// today 2027-07-15: the endorsed policy, and each refusal with its status, code and message.
/// </summary>
public sealed class EndorsePolicyTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private static object Body(decimal? insuredValue = 300_000.00m, string? effectiveDate = "2027-07-15", string? agentName = "Ben Ruiz") =>
        new { insuredValue, effectiveDate, agentName };

    private async Task AssertRefused(HttpResponseMessage response, HttpStatusCode status, long rowsBefore, params (string Code, string? Field, string Message)[] errors)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(
            errors,
            problem.GetProperty("errors").EnumerateArray().Select(error => (
                error.GetProperty("code").GetString()!,
                error.GetProperty("field").GetString(),
                error.GetProperty("message").GetString()!)));
        Assert.Equal(rowsBefore, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "004:US1-AS1")]
    [Trait("Spec", "004:US1-AS4")]
    [Trait("Spec", "004:FR-001")]
    [Trait("Spec", "004:FR-005")]
    public async Task Endorsing_returns_the_policy_with_version_2_and_the_movement()
    {
        await _api.IssueP000001();

        var response = await _api.Endorse("P-000001", Body());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("630.00", policy.GetProperty("premiumInForce").GetRawText());
        Assert.Equal("300000.00", policy.GetProperty("insuredValue").GetRawText());
        var version = policy.GetProperty("versions")[1];
        Assert.Equal(2, version.GetProperty("number").GetInt32());
        Assert.Equal("2027-07-15", version.GetProperty("effectiveDate").GetString());
        var movement = policy.GetProperty("movements")[1];
        Assert.Equal("ENDORSEMENT", movement.GetProperty("type").GetString());
        Assert.Equal("105.86", movement.GetProperty("amount").GetRawText());
        Assert.Equal("Ben Ruiz", movement.GetProperty("recordedBy").GetString());
        Assert.Equal("Insured value changed from 200,000.00 to 300,000.00", movement.GetProperty("reason").GetString());
        Assert.Equal(5, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "004:US1-AS2")]
    public async Task A_lower_value_records_a_return_premium()
    {
        await _api.IssueP000001();

        var response = await _api.Endorse("P-000001", Body(insuredValue: 100_000.00m));

        var policy = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("-105.86", policy.GetProperty("movements")[1].GetProperty("amount").GetRawText());
    }

    [Fact]
    [Trait("Spec", "004:US2-AS4")]
    [Trait("Spec", "004:US2-AS7")]
    [Trait("Spec", "004:FR-006")]
    [Trait("Spec", "004:SC-002")]
    public async Task Field_errors_give_400_with_every_error()
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();

        var response = await _api.Endorse("P-000001", Body(insuredValue: 150_000.005m, effectiveDate: null, agentName: ""));

        await AssertRefused(response, HttpStatusCode.BadRequest, before,
            ("INSURED_VALUE_TOO_PRECISE", "insuredValue", "The insured value can have at most 2 decimals."),
            ("EFFECTIVE_DATE_REQUIRED", "effectiveDate", "Enter the effective date."),
            ("AGENT_NAME_REQUIRED", "agentName", "Enter your name."));
    }

    [Fact]
    [Trait("Spec", "004:US2-AS1")]
    [Trait("Spec", "004:SC-002")]
    public async Task An_unknown_policy_gives_404()
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();

        await AssertRefused(await _api.Endorse("P-999999", Body()), HttpStatusCode.NotFound, before,
            ("POLICY_NOT_FOUND", null, "No policy has this number."));
    }

    [Theory]
    [Trait("Spec", "004:US2-AS2")]
    [Trait("Spec", "004:US2-AS5")]
    [Trait("Spec", "004:SC-002")]
    [InlineData(300_000.00, "2028-01-15", "ENDORSEMENT_DATE_OUT_OF_TERM", "effectiveDate", "The effective date must be between 2027-07-15 and 2028-01-14.")]
    [InlineData(300_000.00, "2027-07-14", "ENDORSEMENT_DATE_OUT_OF_TERM", "effectiveDate", "The effective date must be between 2027-07-15 and 2028-01-14.")]
    [InlineData(200_000.00, "2027-07-15", "ENDORSEMENT_NO_CHANGE", "insuredValue", "The insured value is already 200,000.00.")]
    public async Task A_rule_refusal_gives_422(double value, string date, string code, string field, string message)
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();

        await AssertRefused(await _api.Endorse("P-000001", Body(insuredValue: (decimal)value, effectiveDate: date)),
            HttpStatusCode.UnprocessableEntity, before, (code, field, message));
    }
}
