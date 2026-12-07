using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// 005 over HTTP on P-000001 (Retail shop, 200,000.00, 420.00, term 2027-01-15 to
/// 2028-01-14), today 2027-07-15: the cancelled policy, and each refusal saving nothing.
/// </summary>
public sealed class CancelPolicyTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private static object Body(string? effectiveDate = "2027-07-15", string? agentName = "Ben Ruiz", string? reason = "Business closed") =>
        new { effectiveDate, agentName, reason };

    private async Task AssertRefused(HttpResponseMessage response, HttpStatusCode status, long rowsBefore, params string[] codes)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(codes, problem.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!));
        Assert.Equal(rowsBefore, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "005:US1-AS1")]
    [Trait("Spec", "005:US1-AS4")]
    [Trait("Spec", "005:FR-001")]
    [Trait("Spec", "005:FR-004")]
    public async Task Cancelling_returns_the_cancelled_policy_with_the_refund()
    {
        await _api.IssueP000001();

        var response = await _api.Cancel("P-000001", Body());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("CANCELLED", policy.GetProperty("status").GetString());
        Assert.Equal("0.00", policy.GetProperty("premiumInForce").GetRawText());
        var movement = policy.GetProperty("movements")[1];
        Assert.Equal("CANCELLATION", movement.GetProperty("type").GetString());
        Assert.Equal("-211.73", movement.GetProperty("amount").GetRawText());
        Assert.Equal("Business closed", movement.GetProperty("reason").GetString());
    }

    [Fact]
    [Trait("Spec", "005:US2-AS2")]
    [Trait("Spec", "005:US2-AS3")]
    [Trait("Spec", "005:FR-005")]
    [Trait("Spec", "005:SC-002")]
    public async Task A_cancelled_policy_cannot_be_cancelled_again_or_endorsed()
    {
        await _api.IssueP000001();
        Assert.Equal(HttpStatusCode.OK, (await _api.Cancel("P-000001", Body())).StatusCode);
        var before = _api.PolicyRows();

        await AssertRefused(await _api.Cancel("P-000001", Body()), HttpStatusCode.UnprocessableEntity, before, "POLICY_NOT_ACTIVE");
        await AssertRefused(
            await _api.Endorse("P-000001", new { insuredValue = 300_000.00m, effectiveDate = "2027-07-15", agentName = "Ben Ruiz" }),
            HttpStatusCode.UnprocessableEntity, before, "POLICY_NOT_ACTIVE");
    }

    [Fact]
    [Trait("Spec", "005:US2-AS1")]
    [Trait("Spec", "005:SC-002")]
    public async Task An_unknown_policy_gives_404()
    {
        await _api.IssueP000001();

        await AssertRefused(await _api.Cancel("P-999999", Body()), HttpStatusCode.NotFound, _api.PolicyRows(), "POLICY_NOT_FOUND");
    }

    [Fact]
    [Trait("Spec", "005:US2-AS4")]
    [Trait("Spec", "005:US2-AS5")]
    [Trait("Spec", "005:FR-006")]
    [Trait("Spec", "005:EC-002")]
    public async Task Field_and_date_errors_are_refused()
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();

        await AssertRefused(await _api.Cancel("P-000001", Body(effectiveDate: null, agentName: "")),
            HttpStatusCode.BadRequest, before, "EFFECTIVE_DATE_REQUIRED", "AGENT_NAME_REQUIRED");
        await AssertRefused(await _api.Cancel("P-000001", Body(effectiveDate: "2028-01-15")),
            HttpStatusCode.UnprocessableEntity, before, "ENDORSEMENT_DATE_OUT_OF_TERM");
    }

    [Theory]
    [Trait("Spec", "009:US2-AS2")]
    [Trait("Spec", "009:FR-002")]
    [Trait("Spec", "009:EC-002")]
    [Trait("Spec", "009:FR-006")]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData(501)]
    public async Task A_cancellation_without_a_reason_of_500_characters_or_fewer_is_refused(object? reason)
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();
        var text = reason is int length ? new string('r', length) : (string?)reason;

        var response = await _api.Cancel("P-000001", Body(reason: text));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("errors");
        Assert.Equal(
            [("CANCELLATION_REASON_REQUIRED", "reason", "Enter why the policy is cancelled, in 500 characters or fewer.")],
            errors.EnumerateArray().Select(e => (e.GetProperty("code").GetString(), e.GetProperty("field").GetString(), e.GetProperty("message").GetString())));
        Assert.Equal(before, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "009:US2-AS1")]
    [Trait("Spec", "009:EC-002")]
    public async Task A_reason_is_trimmed_and_500_characters_are_accepted()
    {
        await _api.IssueP000001();
        var reason = new string('r', 500);

        var response = await _api.Cancel("P-000001", Body(reason: $"  {reason} "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var policy = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(reason, policy.GetProperty("movements")[1].GetProperty("reason").GetString());
    }

    [Fact]
    [Trait("Spec", "009:EC-003")]
    public async Task Date_name_and_reason_errors_are_listed_together()
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();

        await AssertRefused(await _api.Cancel("P-000001", Body(effectiveDate: null, agentName: "", reason: null)),
            HttpStatusCode.BadRequest, before, "EFFECTIVE_DATE_REQUIRED", "AGENT_NAME_REQUIRED", "CANCELLATION_REASON_REQUIRED");
    }

    [Fact]
    [Trait("Spec", "009:EC-003")]
    [Trait("Spec", "009:FR-002")]
    public async Task The_reason_is_checked_before_the_policy_is_looked_up()
    {
        await _api.IssueP000001();
        Assert.Equal(HttpStatusCode.OK, (await _api.Cancel("P-000001", Body())).StatusCode);
        var before = _api.PolicyRows();

        await AssertRefused(await _api.Cancel("P-999999", Body(reason: null)), HttpStatusCode.BadRequest, before, "CANCELLATION_REASON_REQUIRED");
        await AssertRefused(await _api.Cancel("P-000001", Body(reason: null)), HttpStatusCode.BadRequest, before, "CANCELLATION_REASON_REQUIRED");
    }

    [Theory]
    [Trait("Spec", "009:US2-AS2")]
    [Trait("Spec", "009:EC-002")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_005_body_without_reason_or_a_reason_over_500_after_trimming_is_refused(bool padded501)
    {
        await _api.IssueP000001();
        var before = _api.PolicyRows();
        object body = padded501
            ? Body(reason: " " + new string('r', 501) + " ")
            : new { effectiveDate = "2027-07-15", agentName = "Ben Ruiz" };

        await AssertRefused(await _api.Cancel("P-000001", body), HttpStatusCode.BadRequest, before, "CANCELLATION_REASON_REQUIRED");
    }
}
