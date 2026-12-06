using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Northgate.Quoting.Contracts;
using Northgate.Quoting.Infrastructure;

namespace Northgate.Quoting.Tests.Application;

/// <summary>
/// The options use case also reads the clock once (002 EC-001, contracts/quoting-module.md):
/// "today" and the start-date window it returns belong to one business day even if the clock
/// passes midnight while they are worked out.
/// </summary>
public sealed class QuoteOptionsClockTests
{
    [Fact]
    [Trait("Spec", "002:EC-001")]
    public async Task Options_read_just_before_midnight_give_today_and_its_window_for_that_day()
    {
        // Options touch no table: the database is never opened.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Northgate"] = "Data Source=:memory:" })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new MidnightCrossingClock());
        services.AddQuotingModule(configuration);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var options = scope.ServiceProvider.GetRequiredService<IQuotingModule>().GetQuoteOptions();

        Assert.Equal(new DateOnly(2026, 12, 5), options.Today);
        Assert.Equal(new DateOnly(2026, 12, 5), options.StartDateMin);
        Assert.Equal(new DateOnly(2027, 2, 3), options.StartDateMax);
    }
}
