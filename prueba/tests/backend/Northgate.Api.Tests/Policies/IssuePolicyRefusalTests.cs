using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// User Story 2 over HTTP: each refusal has its status, codes and catalogue messages
/// (003 contracts/error-codes.md), and saves nothing.
/// </summary>
public sealed class IssuePolicyRefusalTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    /// <summary>Asserts a Problem body with this status and exactly these errors; nothing saved.</summary>
    private async Task AssertRefused(HttpResponseMessage response, HttpStatusCode status, long rowsBefore, params (string Code, string? Field, string Message)[] errors)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.Equal(
            errors,
            problem.GetProperty("errors").EnumerateArray().Select(error => (
                error.GetProperty("code").GetString()!,
                error.GetProperty("field").GetString(),
                error.GetProperty("message").GetString()!)));
        Assert.Equal(rowsBefore, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-003")]
    [Trait("Spec", "003:US2-AS1")]
    [Trait("Spec", "003:EC-001")]
    public async Task An_expired_quote_is_refused_with_422()
    {
        var reference = await _api.CreateQuote();
        // 00:30 on 2027-01-05 in Madrid is still 2027-01-04 in UTC: the business day decides.
        _api.SetNow(new DateTimeOffset(2027, 1, 5, 0, 30, 0, TimeSpan.FromHours(1)));

        var response = await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" });

        await AssertRefused(response, HttpStatusCode.UnprocessableEntity, 0,
            ("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-018")]
    [Trait("Spec", "003:US2-AS5")]
    [Trait("Spec", "003:EC-004")]
    public async Task A_quote_whose_start_date_has_passed_is_refused_with_422()
    {
        var reference = await _api.CreateQuote(startDate: "2026-12-05");
        _api.SetToday(2026, 12, 20);

        var response = await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" });

        await AssertRefused(response, HttpStatusCode.UnprocessableEntity, 0,
            ("QUOTE_START_DATE_PASSED", "quoteReference", "The start date of quote Q-000001, 2026-12-05, has passed. Create a new quote."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-005")]
    [Trait("Spec", "003:US2-AS3")]
    public async Task An_unknown_reference_is_refused_with_422()
    {
        await _api.CreateQuote();

        var response = await _api.Issue(new { quoteReference = "Q-999999", agentName = "Ana Garcia" });

        await AssertRefused(response, HttpStatusCode.UnprocessableEntity, 0,
            ("QUOTE_NOT_FOUND", "quoteReference", "No quote has this reference."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-004")]
    [Trait("Spec", "003:US2-AS2")]
    [Trait("Spec", "003:EC-003")]
    public async Task Issuing_a_quote_twice_is_refused_with_409_naming_the_policy()
    {
        var reference = await _api.CreateQuote();
        Assert.Equal(HttpStatusCode.Created, (await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" })).StatusCode);

        var response = await _api.Issue(new { quoteReference = reference, agentName = "Luis" });

        await AssertRefused(response, HttpStatusCode.Conflict, 3,
            ("QUOTE_ALREADY_ISSUED", "quoteReference", "Quote Q-000001 has already been issued as policy P-000001."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-010")]
    [Trait("Spec", "003:US2-AS6")]
    public async Task A_missing_agent_name_is_refused_with_400()
    {
        var reference = await _api.CreateQuote();

        var response = await _api.Issue(new { quoteReference = reference });

        await AssertRefused(response, HttpStatusCode.BadRequest, 0,
            ("AGENT_NAME_REQUIRED", "agentName", "Enter your name."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-001")]
    public async Task A_missing_quote_reference_is_refused_with_400()
    {
        var response = await _api.Issue(new { agentName = "Ana Garcia" });

        await AssertRefused(response, HttpStatusCode.BadRequest, 0,
            ("QUOTE_REFERENCE_REQUIRED", "quoteReference", "Enter the quote reference."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:EC-012")]
    public async Task A_bad_name_on_an_expired_quote_reports_both_with_400()
    {
        var reference = await _api.CreateQuote();
        _api.SetToday(2027, 1, 5);

        var response = await _api.Issue(new { quoteReference = reference, agentName = "   " });

        await AssertRefused(response, HttpStatusCode.BadRequest, 0,
            ("AGENT_NAME_REQUIRED", "agentName", "Enter your name."),
            ("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote."));
    }

    [Fact]
    [Trait("Spec", "003:US2-AS7")]
    [Trait("Spec", "003:SC-006")]
    [Trait("Spec", "003:FR-016")]
    [Trait("Spec", "003:FR-019")]
    [Trait("Spec", "003:EC-004")]
    public async Task A_quote_both_expired_and_past_its_start_reports_only_expired()
    {
        var reference = await _api.CreateQuote(startDate: "2026-12-05");
        _api.SetToday(2027, 1, 5);

        var response = await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" });

        await AssertRefused(response, HttpStatusCode.UnprocessableEntity, 0,
            ("QUOTE_EXPIRED", "quoteReference", "Quote Q-000001 expired on 2027-01-04. Create a new quote."));
    }

    [Fact]
    [Trait("Spec", "001:EC-015")]
    public async Task An_unreadable_body_is_refused_as_malformed_alone()
    {
        var response = await _api.IssueRaw("""{"quoteReference":""");

        await AssertRefused(response, HttpStatusCode.BadRequest, 0,
            ("REQUEST_MALFORMED", null, "The request could not be read. Check the values and try again."));
    }
}
