using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Northgate.Api.Tests.Policies;

/// <summary>
/// 007 over HTTP: P-000001 "Corner Books" (active) and P-000002 "Bella Pasta" (cancelled), both
/// issued on 2027-01-04 for the term 2027-01-15 to 2028-01-14; the clock is then 2027-07-15.
/// </summary>
public sealed class SearchPoliciesTests : IDisposable
{
    private readonly PolicyApi _api = new();

    public void Dispose() => _api.Dispose();

    private async Task IssueTwo()
    {
        var corner = await _api.CreateQuote(businessName: "Corner Books");
        var bella = await _api.CreateQuote(businessName: "Bella Pasta");
        _api.SetToday(2027, 1, 4);
        foreach (var reference in new[] { corner, bella })
        {
            Assert.Equal(HttpStatusCode.Created, (await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" })).StatusCode);
        }
        _api.SetToday(2027, 7, 15);
        Assert.Equal(HttpStatusCode.OK, (await _api.Cancel("P-000002", new { effectiveDate = "2027-07-15", agentName = "Ben Ruiz", reason = "Business closed" })).StatusCode);
    }

    private async Task<JsonElement> Search(string query)
    {
        var response = await _api.Get("/api/policies" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private static string[] Numbers(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("policyNumber").GetString()!).ToArray();

    [Fact]
    [Trait("Spec", "007:US1-AS1")]
    [Trait("Spec", "007:FR-001")]
    [Trait("Spec", "007:FR-004")]
    [Trait("Spec", "007:EC-001")]
    public async Task Part_of_a_business_name_finds_it_ignoring_case()
    {
        await IssueTwo();

        var page = await Search("?q=%20corner%20");

        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("P-000001", item.GetProperty("policyNumber").GetString());
        Assert.Equal("Corner Books", item.GetProperty("businessName").GetString());
        Assert.Equal("ACTIVE", item.GetProperty("status").GetString());
        Assert.Equal("2027-01-15", item.GetProperty("startDate").GetString());
        Assert.Equal("2028-01-14", item.GetProperty("termEndDate").GetString());
        Assert.Equal("420.00", item.GetProperty("premiumInForce").GetRawText());
    }

    [Fact]
    [Trait("Spec", "007:US1-AS2")]
    [Trait("Spec", "007:EC-001")]
    public async Task A_policy_number_finds_exactly_that_policy()
    {
        await IssueTwo();

        Assert.Equal(["P-000002"], Numbers(await Search("?q=p-000002")));
    }

    [Theory]
    [Trait("Spec", "007:US1-AS3")]
    [Trait("Spec", "007:FR-002")]
    [InlineData("CANCELLED", "P-000002")]
    [InlineData("active", "P-000001")]
    public async Task A_status_alone_filters_the_policies(string status, string number)
    {
        await IssueTwo();

        Assert.Equal([number], Numbers(await Search("?status=" + status)));
    }

    [Fact]
    [Trait("Spec", "007:FR-002")]
    [Trait("Spec", "007:EC-003")]
    public async Task After_the_term_end_date_the_uncancelled_policy_is_expired()
    {
        await IssueTwo();
        _api.SetToday(2028, 1, 15);

        Assert.Equal(["P-000001"], Numbers(await Search("?status=EXPIRED")));
        Assert.Empty(Numbers(await Search("?status=ACTIVE")));
    }

    [Fact]
    [Trait("Spec", "007:US1-AS4")]
    [Trait("Spec", "007:FR-003")]
    [Trait("Spec", "007:EC-002")]
    [Trait("Spec", "007:SC-001")]
    public async Task Results_come_twenty_a_page_newest_first()
    {
        var references = new List<string>();
        for (var i = 0; i < 25; i++)
        {
            references.Add(await _api.CreateQuote(businessName: $"Shop {i + 1}"));
        }
        _api.SetToday(2027, 1, 4);
        foreach (var reference in references)
        {
            Assert.Equal(HttpStatusCode.Created, (await _api.Issue(new { quoteReference = reference, agentName = "Ana Garcia" })).StatusCode);
        }

        var first = await Search("");
        var second = await Search("?page=2");
        var beyond = await Search("?page=3");

        Assert.Equal((1, 20, 25, 2), Totals(first));
        Assert.Equal(Enumerable.Range(6, 20).Reverse().Select(n => $"P-{n:D6}"), Numbers(first));
        Assert.Equal(["P-000005", "P-000004", "P-000003", "P-000002", "P-000001"], Numbers(second));
        Assert.Empty(Numbers(beyond));
        Assert.Equal(25, beyond.GetProperty("totalItems").GetInt32());
    }

    private static (int, int, int, int) Totals(JsonElement page) => (
        page.GetProperty("page").GetInt32(),
        page.GetProperty("pageSize").GetInt32(),
        page.GetProperty("totalItems").GetInt32(),
        page.GetProperty("totalPages").GetInt32());

    [Fact]
    [Trait("Spec", "007:US1-AS5")]
    [Trait("Spec", "007:FR-006")]
    public async Task No_match_gives_an_empty_page_and_changes_nothing()
    {
        await IssueTwo();
        var rows = _api.PolicyRows();

        var page = await Search("?q=nowhere");

        Assert.Empty(Numbers(page));
        Assert.Equal((1, 20, 0, 0), Totals(page));
        Assert.Equal(rows, _api.PolicyRows());
    }

    [Theory]
    [Trait("Spec", "007:EC-002")]
    [Trait("Spec", "007:FR-006")]
    [InlineData("?page=0", "SEARCH_PAGE_INVALID", "page")]
    [InlineData("?pageSize=101", "SEARCH_PAGE_INVALID", "pageSize")]
    [InlineData("?pageSize=x", "SEARCH_PAGE_INVALID", "pageSize")]
    [InlineData("?status=LAPSED", "SEARCH_STATUS_INVALID", "status")]
    public async Task Invalid_parameters_give_400_with_the_code(string query, string code, string field)
    {
        var response = await _api.Get("/api/policies" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var error = Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken))
            .GetProperty("errors").EnumerateArray());
        Assert.Equal(code, error.GetProperty("code").GetString());
        Assert.Equal(field, error.GetProperty("field").GetString());
    }
}
