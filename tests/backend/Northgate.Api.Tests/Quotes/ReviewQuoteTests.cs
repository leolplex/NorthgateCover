using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Northgate.Api.Tests.Infrastructure;
using Northgate.Api.Tests.Policies;

namespace Northgate.Api.Tests.Quotes;

/// <summary>
/// 008 US2: POST /api/quotes/{reference}/review approves, or declines with a reason, a valid
/// quote that needs review, once. Today is 2026-12-05; Q-000001 is for 1,200,000.00.
/// </summary>
public sealed class ReviewQuoteTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private Task<string> CreateLargeQuote() => _api.CreateQuote("OFFICE", 1_200_000.00m);

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    /// <summary>Each error as "code|field|message".</summary>
    private static async Task<string[]> Errors(HttpResponseMessage response) =>
        [.. (await Json(response)).GetProperty("errors").EnumerateArray()
            .Select(e => $"{e.GetProperty("code").GetString()}|{e.GetProperty("field").GetString()}|{e.GetProperty("message").GetString()}")];

    private static readonly object Approve = new { decision = "APPROVE", reviewerName = "  Ana Garcia ", reason = "ignored" };

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS2")]
    [Trait("Spec", "008:FR-003")]
    public async Task US2AS2_an_approval_records_who_and_when_and_returns_the_quote()
    {
        await CreateLargeQuote();

        var response = await _api.Review("q-000001", Approve);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var quote = await Json(response);
        Assert.Equal("Q-000001", quote.GetProperty("reference").GetString());
        Assert.Equal(
            """{"needed":true,"threshold":1000000.00,"decision":"APPROVED","reviewerName":"Ana Garcia","reviewedOn":"2026-12-05","reason":null}""",
            quote.GetProperty("review").GetRawText());
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS3")]
    [Trait("Spec", "008:FR-003")]
    public async Task US2AS3_a_decline_records_the_reason_and_the_lookup_shows_it()
    {
        await CreateLargeQuote();
        _api.SetToday(2026, 12, 7);

        var response = await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = "Ana Garcia", reason = " Value not supported by the survey. " });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var found = await Json(await _api.Get("/api/quotes/Q-000001"));
        Assert.Equal(
            """{"needed":true,"threshold":1000000.00,"decision":"DECLINED","reviewerName":"Ana Garcia","reviewedOn":"2026-12-07","reason":"Value not supported by the survey."}""",
            found.GetProperty("quote").GetProperty("review").GetRawText());
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS4")]
    [Trait("Spec", "008:FR-005")]
    public async Task US2AS4_a_second_review_is_refused_and_the_first_is_kept()
    {
        await CreateLargeQuote();
        Assert.Equal(HttpStatusCode.OK, (await _api.Review("Q-000001", Approve)).StatusCode);

        var response = await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = "Ben Ruiz", reason = "Too large" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["QUOTE_ALREADY_REVIEWED|quoteReference|Quote Q-000001 has already been reviewed."], await Errors(response));
        var review = (await Json(await _api.Get("/api/quotes/Q-000001"))).GetProperty("quote").GetProperty("review");
        Assert.Equal("APPROVED", review.GetProperty("decision").GetString());
    }

    [Fact]
    [Trait("Spec", "008:SC-001")]
    [Trait("Spec", "008:US2-AS4")]
    [Trait("Spec", "008:FR-005")]
    public async Task US2AS4_a_quote_that_does_not_need_review_cannot_be_reviewed()
    {
        await _api.CreateQuote("OFFICE", 999_999.99m);

        var response = await _api.Review("Q-000001", Approve);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(["QUOTE_REVIEW_NOT_NEEDED|quoteReference|Quote Q-000001 does not need review."], await Errors(response));
    }

    [Fact]
    [Trait("Spec", "008:EC-002")]
    [Trait("Spec", "008:FR-005")]
    public async Task EC002_an_expired_quote_cannot_be_reviewed()
    {
        await CreateLargeQuote();
        _api.SetToday(2027, 1, 5);

        var response = await _api.Review("Q-000001", Approve);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(["QUOTE_EXPIRED|quoteReference|Quote Q-000001 expired on 2027-01-04. Create a new quote."], await Errors(response));
    }

    [Fact]
    [Trait("Spec", "008:EC-002")]
    [Trait("Spec", "008:FR-005")]
    public async Task EC002_expiry_is_checked_before_an_earlier_review()
    {
        await CreateLargeQuote();
        await _api.Review("Q-000001", Approve);
        _api.SetToday(2027, 1, 5);

        var response = await _api.Review("Q-000001", Approve);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(["QUOTE_EXPIRED|quoteReference|Quote Q-000001 expired on 2027-01-04. Create a new quote."], await Errors(response));
    }

    [Fact]
    [Trait("Spec", "008:EC-002")]
    public async Task EC002_the_last_valid_day_can_still_be_reviewed()
    {
        await CreateLargeQuote();
        _api.SetToday(2027, 1, 4);

        Assert.Equal(HttpStatusCode.OK, (await _api.Review("Q-000001", Approve)).StatusCode);
    }

    [Theory]
    [Trait("Spec", "008:FR-005")]
    [InlineData("Q-999999")]
    [InlineData("not-a-quote")]
    public async Task FR005_an_unknown_quote_is_404_as_the_lookup(string reference)
    {
        var response = await _api.Review(reference, Approve);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(["QUOTE_NOT_FOUND||No quote has this reference."], await Errors(response));
    }

    [Fact]
    [Trait("Spec", "008:EC-003")]
    [Trait("Spec", "008:FR-005")]
    public async Task EC003_every_field_error_is_listed_before_the_quote_is_looked_up()
    {
        var response = await _api.Review("Q-999999", new { decision = "MAYBE", reviewerName = "  " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ["REVIEW_DECISION_INVALID|decision|Choose approve or decline.", "AGENT_NAME_REQUIRED|reviewerName|Enter your name."],
            await Errors(response));
    }

    [Theory]
    [Trait("Spec", "008:EC-003")]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData(501)]
    public async Task EC003_a_decline_needs_a_reason_of_500_characters_or_fewer(object? reason)
    {
        await CreateLargeQuote();
        var text = reason is int length ? new string('r', length) : (string?)reason;

        var response = await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = new string('a', 101), reason = text });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            [
                "AGENT_NAME_TOO_LONG|reviewerName|Your name must be 100 characters or fewer.",
                "REVIEW_REASON_REQUIRED|reason|Enter why the quote is declined, in 500 characters or fewer.",
            ],
            await Errors(response));
    }

    [Fact]
    [Trait("Spec", "008:EC-003")]
    public async Task EC003_a_reason_of_exactly_500_characters_is_accepted()
    {
        await CreateLargeQuote();

        var response = await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = "Ana Garcia", reason = new string('r', 500) });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    [Trait("Spec", "008:EC-003")]
    public async Task EC003_a_name_of_100_characters_and_a_reason_of_1_character_are_accepted()
    {
        await CreateLargeQuote();
        var name = new string('a', 100);

        var response = await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = name, reason = " r " });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var review = (await Json(response)).GetProperty("review");
        Assert.Equal(name, review.GetProperty("reviewerName").GetString());
        Assert.Equal("r", review.GetProperty("reason").GetString());
    }

    [Theory]
    [Trait("Spec", "008:FR-005")]
    [InlineData("{")]
    [InlineData("""{"decision":1,"reviewerName":"Ana Garcia"}""")]
    public async Task FR005_an_unreadable_body_is_REQUEST_MALFORMED(string body)
    {
        await CreateLargeQuote();

        var response = await _api.ReviewRaw("Q-000001", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["REQUEST_MALFORMED||The request could not be read. Check the values and try again."], await Errors(response));
    }

    [Theory]
    [Trait("Spec", "008:FR-003")]
    [InlineData("UPDATE QuoteReviews SET Decision = 'APPROVED'")]
    [InlineData("DELETE FROM QuoteReviews")]
    public async Task FR003_a_saved_review_never_changes(string sql)
    {
        await CreateLargeQuote();
        await _api.Review("Q-000001", new { decision = "DECLINE", reviewerName = "Ana Garcia", reason = "No" });

        var error = Assert.Throws<SqliteException>(() => _api.Execute(sql));

        Assert.Contains("Quote reviews are immutable", error.Message, StringComparison.Ordinal);
    }
}
