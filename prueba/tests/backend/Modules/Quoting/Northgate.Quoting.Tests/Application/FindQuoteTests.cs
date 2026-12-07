using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Northgate.BuildingBlocks.Rating;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Infrastructure;

namespace Northgate.Quoting.Tests.Application;

/// <summary>
/// Other modules read a saved quote only through IQuotingModule.FindQuoteAsync (003 research
/// P-02): the reference is trimmed and matched ignoring case, anything that is not a quote
/// reference finds nothing, and quotes saved before this operation existed are found too.
/// </summary>
public sealed class FindQuoteTests : IAsyncDisposable
{
    // A named shared in-memory database, private to this test class instance.
    private readonly SqliteConnection _keepAlive;
    private readonly ServiceProvider _provider;

    public FindQuoteTests()
    {
        var connectionString = $"Data Source=find-quote-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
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

    private Task<CreatedQuote> Create() => WithModule(async quoting =>
    {
        var result = await quoting.CreateQuoteAsync(
            new CreateQuote("Corner Books", "RETAIL_SHOP", 200_000.00m, "2027-01-15"),
            TestContext.Current.CancellationToken);
        return Assert.IsType<CreatedQuote>(result.Quote);
    });

    private Task<CreatedQuote?> Find(string? reference) =>
        WithModule(quoting => quoting.FindQuoteAsync(reference, TestContext.Current.CancellationToken));

    [Theory]
    [Trait("Spec", "003:FR-015")]
    [Trait("Spec", "003:EC-006")]
    [InlineData("Q-000001")]
    [InlineData(" q-000001 ")]
    [InlineData("q-000001")]
    public async Task A_saved_quote_is_found_by_its_reference_trimmed_and_in_any_case(string reference)
    {
        var created = await Create();

        var found = await Find(reference);

        Assert.Equal(created, found);
        Assert.Equal("Q-000001", found!.Reference);
        Assert.Equal(420.00m, found.Breakdown.AnnualPremium);
        Assert.Equal("420.00", found.Breakdown.AnnualPremium.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [Trait("Spec", "003:EC-006")]
    [InlineData("Q-999999")]
    [InlineData("ABC")]
    [InlineData("Q-")]
    [InlineData("Q-00000A")]
    [InlineData("Q-99999999999999999999")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Anything_that_is_not_a_saved_quote_reference_finds_nothing(string? reference)
    {
        await Create();

        Assert.Null(await Find(reference));
    }

    [Fact]
    [Trait("Spec", "003:EC-007")]
    public async Task A_quote_stored_as_R01_stored_it_is_found_with_every_value()
    {
        // The row exactly as the R01 host wrote RC-02 on 2026-12-05T10:00 Europe/Madrid
        // (tests/backend/Northgate.Api.Tests/Characterization/UpgradeFromR01Tests.cs).
        using (var command = _keepAlive.CreateCommand())
        {
            command.CommandText = """
                INSERT INTO "Quotes" VALUES (1, 'Corner Books', 'RESTAURANT', 60000000, '2027-01-15', '2028-01-14', 204000, 20400, 0, 224400, '2026-12-05 10:00:00+01:00', '2026-12-05', '2027-01-04');
                """;
            command.ExecuteNonQuery();
        }

        var found = await Find("Q-000001");

        Assert.NotNull(found);
        Assert.Equal(BusinessType.Restaurant, found.BusinessType);
        Assert.Equal(600_000.00m, found.InsuredValue);
        Assert.Equal(new PremiumBreakdown(2_040.00m, 204.00m, 0.00m, 2_244.00m), found.Breakdown);
        Assert.Equal(new DateOnly(2027, 1, 15), found.StartDate);
        Assert.Equal(new DateOnly(2028, 1, 14), found.TermEndDate);
        Assert.Equal(new DateOnly(2026, 12, 5), found.CreatedOn);
        Assert.Equal(new DateOnly(2027, 1, 4), found.ValidUntil);
    }
}
