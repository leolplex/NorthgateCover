using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// The Development fixed clock (BusinessCalendar:FixedNow) is host configuration and still
/// applies after the restructure, in Development only (002 EC-002). Unlike NorthgateApiFactory,
/// this host keeps Program.cs's own clock choice; only the database is in memory.
/// </summary>
public sealed class DevelopmentClockTests
{
    private const string FixedNow = "2027-03-01T12:00:00+01:00";

    private sealed class HostWithFixedNowSetting(string environment) : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            _connection.Open();
            builder.UseEnvironment(environment);
            builder.UseSetting("BusinessCalendar:FixedNow", FixedNow);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<QuotingDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<QuotingDbContext>>();
                services.AddDbContext<QuotingDbContext>(options => options.UseSqlite(_connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) { _connection.Dispose(); }
        }
    }

    [Fact]
    [Trait("Spec", "002:EC-002")]
    public async Task In_Development_today_comes_from_the_fixed_clock()
    {
        using var factory = new HostWithFixedNowSetting("Development");
        using var client = factory.CreateClient();

        var options = await client.GetFromJsonAsync<JsonElement>(
            new Uri("/api/quote-options", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("2027-03-01", options.GetProperty("today").GetString());
    }

    [Fact]
    [Trait("Spec", "002:EC-002")]
    public void Outside_Development_the_setting_is_ignored_and_the_system_clock_is_used()
    {
        using var factory = new HostWithFixedNowSetting("Testing");

        Assert.Same(TimeProvider.System, factory.Services.GetRequiredService<TimeProvider>());
    }
}
