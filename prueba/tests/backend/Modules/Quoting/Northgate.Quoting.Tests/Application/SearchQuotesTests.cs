using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Infrastructure;

namespace Northgate.Quoting.Tests.Application;

/// <summary>
/// IQuotingModule.SearchQuotesAsync (011:FR-009): text in the form of a quote reference matches
/// that reference only (011:EC-002); other text matches part of the business name ignoring
/// case; newest first, in pages, with the 007 page checks.
/// </summary>
public sealed class SearchQuotesTests : IAsyncDisposable
{
    private readonly SqliteConnection _keepAlive;
    private readonly ServiceProvider _provider;

    public SearchQuotesTests()
    {
        var connectionString = $"Data Source=search-quotes-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(connectionString);
        _keepAlive.Open();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Northgate"] = connectionString })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1))));
        services.AddQuotingModule(configuration);
        _provider = services.BuildServiceProvider();
        _provider.MigrateQuotingDatabase();
    }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _keepAlive.DisposeAsync();
    }

    private async Task<T> WithModule<T>(Func<IQuotingModule, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IQuotingModule>());
    }

    private async Task CreateAll(params string[] businessNames)
    {
        foreach (var name in businessNames)
        {
            await WithModule(async quoting =>
            {
                var result = await quoting.CreateQuoteAsync(
                    new CreateQuote(name, "RETAIL_SHOP", 200_000.00m, "2027-01-15"),
                    TestContext.Current.CancellationToken);
                return Assert.IsType<CreatedQuote>(result.Quote);
            });
        }
    }

    private Task<QuoteSearchResult> Search(string? text, string? page = null, string? pageSize = null) =>
        WithModule(quoting => quoting.SearchQuotesAsync(
            new QuoteSearch(text, page, pageSize), TestContext.Current.CancellationToken));

    private static string[] References(QuoteSearchResult result) =>
        Assert.IsType<QuoteSearchPage>(result.Page).Items.Select(quote => quote.Reference).ToArray();

    [Theory]
    [Trait("Spec", "011:FR-009")]
    [Trait("Spec", "011:EC-002")]
    [InlineData("Q-000002")]
    [InlineData(" q-000002 ")]
    public async Task A_quote_reference_finds_that_quote_only(string text)
    {
        await CreateAll("Corner Books", "Q-000002 Traders", "Harbour Kitchen");

        var result = await Search(text);

        Assert.Equal(["Q-000002"], References(result));
        Assert.Equal("Q-000002 Traders", result.Page!.Items[0].BusinessName);
    }

    [Theory]
    [Trait("Spec", "011:EC-002")]
    [InlineData("Q-000099")]
    [InlineData("Q-99999999999999999999")]
    public async Task A_quote_reference_no_quote_has_finds_nothing_not_a_name_match(string text)
    {
        await CreateAll("Corner Books", "Q-000099 Traders", "Q-99999999999999999999 Ltd");

        var result = await Search(text);

        Assert.Empty(References(result));
        Assert.Equal(0, result.Page!.TotalItems);
        Assert.Equal(0, result.Page.TotalPages);
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Other_text_matches_part_of_the_business_name_ignoring_case_newest_first()
    {
        await CreateAll("Harbour Kitchen", "Corner Books", "Old Harbour Bakery");

        var result = await Search("  harbour ");

        Assert.Equal(["Q-000003", "Q-000001"], References(result));
    }

    [Theory]
    [Trait("Spec", "011:FR-009")]
    [InlineData("100%", "Q-000001")]
    [InlineData("a_b", "Q-000003")]
    public async Task Like_wildcards_in_the_text_are_matched_as_typed(string text, string expected)
    {
        await CreateAll("100% Coffee", "1000 Coffees", "a_b Studio", "axb Studio");

        Assert.Equal([expected], References(await Search(text)));
    }

    [Theory]
    [Trait("Spec", "011:FR-009")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_text_lists_every_quote(string? text)
    {
        await CreateAll("Corner Books", "Harbour Kitchen");

        Assert.Equal(["Q-000002", "Q-000001"], References(await Search(text)));
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Results_come_in_pages_with_the_totals()
    {
        await CreateAll("Shop A", "Shop B", "Shop C", "Shop D", "Shop E");

        var result = await Search("shop", page: "2", pageSize: "2");

        Assert.Equal(["Q-000003", "Q-000002"], References(result));
        Assert.Equal(2, result.Page!.Page);
        Assert.Equal(2, result.Page.PageSize);
        Assert.Equal(5, result.Page.TotalItems);
        Assert.Equal(3, result.Page.TotalPages);
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Page_and_page_size_default_to_1_and_20()
    {
        await CreateAll("Corner Books");

        var page = Assert.IsType<QuoteSearchPage>((await Search(null)).Page);

        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
    }

    [Fact]
    [Trait("Spec", "011:FR-009")]
    public async Task Each_quote_carries_what_a_case_needs_review_and_validity_included()
    {
        await CreateAll("Corner Books");

        var quote = Assert.Single(Assert.IsType<QuoteSearchPage>((await Search("corner")).Page).Items);

        Assert.Equal(new DateOnly(2026, 12, 5), quote.CreatedOn);
        Assert.Equal(new DateOnly(2027, 1, 4), quote.ValidUntil);
        Assert.Equal(420.00m, quote.Breakdown.AnnualPremium);
        Assert.False(quote.Review.Needed);
    }

    [Theory]
    [Trait("Spec", "011:FR-009")]
    [InlineData("0", null, "page")]
    [InlineData("x", null, "page")]
    [InlineData(null, "0", "pageSize")]
    [InlineData(null, "101", "pageSize")]
    public async Task An_invalid_page_or_page_size_is_refused_with_SEARCH_PAGE_INVALID(
        string? page, string? pageSize, string field)
    {
        var result = await Search(null, page, pageSize);

        Assert.Null(result.Page);
        var error = Assert.Single(result.Errors);
        Assert.Equal("SEARCH_PAGE_INVALID", error.Code);
        Assert.Equal(field, error.Field);
        Assert.Equal("The page must be 1 or more and the page size from 1 to 100.", error.Message);
    }
}
