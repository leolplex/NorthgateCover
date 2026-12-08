using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Northgate.Policy.Contracts;
using Northgate.Policy.Infrastructure;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Infrastructure;

namespace Northgate.Policy.Tests.Application;

/// <summary>
/// IPolicyModule.SearchQuotesAsync (011:FR-009, FR-010): Quoting's page of quotes, each with its
/// issue status and policy number worked out as FindQuoteToIssueAsync does. Quotes are created
/// on 2026-12-05 (valid until 2027-01-04, cover from 2027-01-15).
/// </summary>
public sealed class SearchQuotesTests : IAsyncDisposable
{
    private readonly SqliteConnection _keepAlive;
    private readonly ServiceProvider _provider;
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1)));

    public SearchQuotesTests()
    {
        var connectionString = $"Data Source=search-cases-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Northgate"] = connectionString })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(_clock);
        services.AddQuotingModule(configuration);
        services.AddPolicyModule(configuration);
        _provider = services.BuildServiceProvider();
        _provider.MigrateQuotingDatabase();
        _provider.MigratePolicyDatabase();
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }

    private async Task<T> With<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    private Task<CreatedQuote> CreateQuote(string businessName, decimal insuredValue = 200_000.00m) =>
        With(async services =>
        {
            var result = await services.GetRequiredService<IQuotingModule>().CreateQuoteAsync(
                new CreateQuote(businessName, "RETAIL_SHOP", insuredValue, "2027-01-15"),
                TestContext.Current.CancellationToken);
            return Assert.IsType<CreatedQuote>(result.Quote);
        });

    private Task<IssuePolicyResult> Issue(string reference) =>
        With(services => services.GetRequiredService<IPolicyModule>().IssuePolicyAsync(
            new IssuePolicy(reference, "Ana Garcia"), TestContext.Current.CancellationToken));

    private Task<QuoteSearchItemResult> Search(string? text, string? page = null, string? pageSize = null) =>
        With(services => services.GetRequiredService<IPolicyModule>().SearchQuotesAsync(
            new QuoteSearch(text, page, pageSize), TestContext.Current.CancellationToken));

    private static IReadOnlyList<QuoteSearchItem> Items(QuoteSearchItemResult result) =>
        Assert.IsType<QuoteSearchItemPage>(result.Page).Items;

    [Fact]
    [Trait("Spec", "011:FR-009")]
    [Trait("Spec", "011:US3-AS2")]
    public async Task Each_quote_says_whether_and_as_which_policy_it_was_issued()
    {
        await CreateQuote("Harbour Kitchen");
        await CreateQuote("Harbour Books");
        Assert.NotNull((await Issue("Q-000001")).Policy);

        var items = Items(await Search("harbour"));

        Assert.Equal(
            [("Q-000002", QuoteIssueStatus.Valid, (string?)null), ("Q-000001", QuoteIssueStatus.Issued, "P-000001")],
            items.Select(item => (item.Reference, item.IssueStatus, item.PolicyNumber)).ToArray());
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task A_quote_past_its_validity_and_never_issued_is_expired()
    {
        await CreateQuote("Corner Books");
        await CreateQuote("Bella Pasta");
        Assert.NotNull((await Issue("Q-000002")).Policy);
        _clock.SetUtcNow(new DateTimeOffset(2027, 1, 5, 10, 0, 0, TimeSpan.FromHours(1)));

        var items = Items(await Search(null));

        Assert.Equal(
            [QuoteIssueStatus.Issued, QuoteIssueStatus.Expired],
            items.Select(item => item.IssueStatus).ToArray());
    }

    [Fact]
    [Trait("Spec", "011:US3-AS4")]
    public async Task A_quote_that_was_never_issued_is_found_by_its_business_name()
    {
        await CreateQuote("Corner Books");

        var item = Assert.Single(Items(await Search("corner")));

        Assert.Equal("Q-000001", item.Reference);
        Assert.Equal("Corner Books", item.BusinessName);
        Assert.Equal(new DateOnly(2026, 12, 5), item.CreatedOn);
        Assert.Equal(420.00m, item.AnnualPremium);
        Assert.Equal(QuoteIssueStatus.Valid, item.IssueStatus);
        Assert.Null(item.PolicyNumber);
    }

    [Fact]
    [Trait("Spec", "011:FR-010")]
    public async Task An_issued_quote_is_listed_once()
    {
        await CreateQuote("Corner Books");
        Assert.NotNull((await Issue("Q-000001")).Policy);

        var result = await Search("corner");

        Assert.Single(Items(result));
        Assert.Equal(1, result.Page!.TotalItems);
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Review_needed_and_its_decision_are_given()
    {
        await CreateQuote("Grand Hotel", 1_200_000.00m);
        await With(services => services.GetRequiredService<IQuotingModule>().ReviewQuoteAsync(
            new ReviewQuote("Q-000001", "DECLINE", "Ana Garcia", "Too large"), TestContext.Current.CancellationToken));
        await CreateQuote("Grand Cafe", 1_200_000.00m);

        var items = Items(await Search("grand"));

        Assert.Equal(
            [(true, (ReviewDecision?)null), (true, ReviewDecision.Declined)],
            items.Select(item => (item.ReviewNeeded, item.ReviewDecision)).ToArray());
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Paging_and_its_refusals_come_from_the_quote_search()
    {
        await CreateQuote("Shop A");
        await CreateQuote("Shop B");
        await CreateQuote("Shop C");

        var page = Assert.IsType<QuoteSearchItemPage>((await Search("shop", "2", "2")).Page);
        var refused = await Search(null, "0");

        Assert.Equal(["Q-000001"], page.Items.Select(item => item.Reference).ToArray());
        Assert.Equal((2, 2, 3, 2), (page.Page, page.PageSize, page.TotalItems, page.TotalPages));
        Assert.Null(refused.Page);
        var error = Assert.Single(refused.Errors);
        Assert.Equal(("SEARCH_PAGE_INVALID", "page"), (error.Code, error.Field));
    }
}
