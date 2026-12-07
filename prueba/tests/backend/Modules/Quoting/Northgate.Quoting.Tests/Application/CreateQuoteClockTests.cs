using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Infrastructure;

namespace Northgate.Quoting.Tests.Application;

/// <summary>
/// The module reads the clock once per request, at its boundary (002 EC-001, as 001 EC-008):
/// a request validated just before business midnight is created on the same business day, even
/// if the clock passes midnight while it is handled.
/// </summary>
public sealed class CreateQuoteClockTests
{

    [Fact]
    [Trait("Spec", "002:EC-001")]
    public async Task A_quote_validated_before_midnight_is_dated_that_business_day()
    {
        // A named shared in-memory database lives while one connection to it stays open. The name
        // is this test's own, so no other test in the process can see or change its rows.
        const string connectionString = "Data Source=create-quote-clock-test;Mode=Memory;Cache=Shared";
        using var keepAlive = new SqliteConnection(connectionString);
        keepAlive.Open();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Northgate"] = connectionString })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new MidnightCrossingClock());
        services.AddQuotingModule(configuration);
        await using var provider = services.BuildServiceProvider();
        provider.MigrateQuotingDatabase();

        await using var scope = provider.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IQuotingModule>().CreateQuoteAsync(
            new CreateQuote("Corner Books", "RETAIL_SHOP", 200_000.00m, "2026-12-05"),
            TestContext.Current.CancellationToken);

        Assert.Empty(result.Errors);
        var quote = Assert.IsType<CreatedQuote>(result.Quote);
        Assert.Equal(new DateOnly(2026, 12, 5), quote.CreatedOn);
        Assert.Equal(new DateOnly(2026, 12, 5), quote.StartDate);
    }
}
