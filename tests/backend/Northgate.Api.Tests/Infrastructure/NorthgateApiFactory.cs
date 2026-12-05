using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Northgate.Api.Persistence;

namespace Northgate.Api.Tests.Infrastructure;

/// <summary>
/// The API host for tests: the business clock pinned to 2026-12-05T10:00 Europe/Madrid and a
/// shared in-memory SQLite database, the same engine as production (research R-05).
/// </summary>
public class NorthgateApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset DefaultNow = new(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1));

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public NorthgateApiFactory()
    {
        _connection.Open();
    }

    public FakeTimeProvider Clock { get; } = new(DefaultNow);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            services.RemoveAll<DbContextOptions<NorthgateDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<NorthgateDbContext>>();
            services.AddDbContext<NorthgateDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<NorthgateDbContext>().Database.EnsureCreated();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) { _connection.Dispose(); }
    }
}
