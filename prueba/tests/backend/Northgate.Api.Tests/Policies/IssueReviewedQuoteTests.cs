using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// 008 US2 through the API: Q-000001 is for 1,200,000.00 and needs review; issuing it waits for
/// an approval, a decline blocks it, and Find quote's blockedBy says so (FR-004).
/// </summary>
public sealed class IssueReviewedQuoteTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private static readonly object IssueQ000001 = new { quoteReference = "Q-000001", agentName = "Ben Ruiz" };

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private async Task<JsonElement> Lookup() => await Json(await _api.Get("/api/quotes/Q-000001"));

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS1")]
    [Trait("Spec", "008:FR-004")]
    [Trait("Spec", "008:FR-005")]
    public async Task US2AS1_a_quote_that_needs_review_is_refused_and_the_lookup_says_why()
    {
        await _api.CreateQuote("OFFICE", 1_200_000.00m);

        var response = await _api.Issue(IssueQ000001);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        const string error = """{"code":"QUOTE_REVIEW_REQUIRED","field":"quoteReference","message":"Quote Q-000001 needs review before a policy can be issued."}""";
        Assert.Equal(error, (await Json(response)).GetProperty("errors")[0].GetRawText());
        var found = await Lookup();
        Assert.Equal("VALID", found.GetProperty("status").GetString());
        Assert.Equal(error, found.GetProperty("blockedBy").GetRawText());
        Assert.Equal(0, _api.PolicyRows());
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS2")]
    [Trait("Spec", "008:FR-004")]
    public async Task US2AS2_an_approved_quote_can_be_issued()
    {
        await _api.CreateQuote("OFFICE", 1_200_000.00m);
        Assert.Equal(HttpStatusCode.OK, (await _api.Review("Q-000001", new { decision = "APPROVE", reviewerName = "Ana Garcia" })).StatusCode);

        Assert.Equal(JsonValueKind.Null, (await Lookup()).GetProperty("blockedBy").ValueKind);
        Assert.Equal(HttpStatusCode.Created, (await _api.Issue(IssueQ000001)).StatusCode);
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS3")]
    [Trait("Spec", "008:FR-004")]
    public async Task US2AS3_a_declined_quote_cannot_be_issued()
    {
        await _api.CreateQuote("OFFICE", 1_200_000.00m);
        await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = "Ana Garcia", reason = "Value not supported" });

        var response = await _api.Issue(IssueQ000001);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        const string error = """{"code":"QUOTE_REVIEW_DECLINED","field":"quoteReference","message":"Quote Q-000001 was declined in review and cannot be issued."}""";
        Assert.Equal(error, (await Json(response)).GetProperty("errors")[0].GetRawText());
        Assert.Equal(error, (await Lookup()).GetProperty("blockedBy").GetRawText());
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US1-AS2")]
    [Trait("Spec", "008:FR-004")]
    public async Task A_quote_under_the_threshold_is_issued_without_review()
    {
        await _api.CreateQuote("OFFICE", 999_999.99m);

        Assert.Equal(HttpStatusCode.Created, (await _api.Issue(IssueQ000001)).StatusCode);
    }
}
