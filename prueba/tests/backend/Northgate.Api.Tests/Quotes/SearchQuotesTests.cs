using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Northgate.Api.Tests.Policies;

namespace Northgate.Api.Tests.Quotes;

/// <summary>
/// GET /api/quotes (011:FR-009) over HTTP: Q-000001 "Corner Books" issued as P-000001 on
/// 2026-12-05, and Q-000002 "Corner Cafe" never issued.
/// </summary>
public sealed class SearchQuotesTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private async Task CreateTwo()
    {
        var books = await _api.CreateQuote(businessName: "Corner Books");
        await _api.CreateQuote(businessName: "Corner Cafe");
        Assert.Equal(HttpStatusCode.Created, (await _api.Issue(new { quoteReference = books, agentName = "Ana Garcia" })).StatusCode);
    }

    private async Task<JsonElement> Search(string query)
    {
        var response = await _api.Get("/api/quotes" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static string[] References(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("reference").GetString()!).ToArray();

    [Fact]
    [Trait("Spec", "011:FR-009")]
    [Trait("Spec", "011:US3-AS2")]
    [Trait("Spec", "011:US3-AS4")]
    public async Task Part_of_a_business_name_finds_each_quote_with_its_issue_status_newest_first()
    {
        await CreateTwo();

        var page = await Search("?q=%20corner%20");

        var items = page.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal(["Q-000002", "Q-000001"], References(page));
        Assert.Equal("Corner Cafe", items[0].GetProperty("businessName").GetString());
        Assert.Equal("2026-12-05", items[0].GetProperty("createdOn").GetString());
        Assert.Equal("420.00", items[0].GetProperty("annualPremium").GetRawText());
        Assert.False(items[0].GetProperty("reviewNeeded").GetBoolean());
        Assert.Equal(JsonValueKind.Null, items[0].GetProperty("reviewDecision").ValueKind);
        Assert.Equal("VALID", items[0].GetProperty("issueStatus").GetString());
        Assert.Equal(JsonValueKind.Null, items[0].GetProperty("policyNumber").ValueKind);
        Assert.Equal("ISSUED", items[1].GetProperty("issueStatus").GetString());
        Assert.Equal("P-000001", items[1].GetProperty("policyNumber").GetString());
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(20, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, page.GetProperty("totalItems").GetInt32());
        Assert.Equal(1, page.GetProperty("totalPages").GetInt32());
    }

    [Theory]
    [Trait("Spec", "011:FR-009")]
    [Trait("Spec", "011:EC-002")]
    [InlineData("?q=q-000002", new[] { "Q-000002" })]
    [InlineData("?q=Q-000009", new string[0])]
    public async Task A_quote_reference_finds_that_quote_only(string query, string[] expected)
    {
        await CreateTwo();

        Assert.Equal(expected, References(await Search(query)));
    }

    [Fact]
    [Trait("Spec", "011:FR-010")]
    public async Task An_issued_quote_is_listed_once()
    {
        await CreateTwo();

        var page = await Search("?q=books");

        Assert.Equal(["Q-000001"], References(page));
    }

    [Theory]
    [Trait("Spec", "011:FR-009")]
    [InlineData("?page=0", "page")]
    [InlineData("?pageSize=101", "pageSize")]
    public async Task An_invalid_page_is_refused_in_the_010_problem_format(string query, string field)
    {
        var response = await _api.Get("/api/quotes" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("SEARCH_PAGE_INVALID", error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
        Assert.Equal("The page must be 1 or more and the page size from 1 to 100.", error.GetProperty("message").GetString());
    }
}
