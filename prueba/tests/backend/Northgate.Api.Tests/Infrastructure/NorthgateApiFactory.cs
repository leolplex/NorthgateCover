using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Northgate.Policy.Infrastructure.Persistence;
using Northgate.Quoting.Infrastructure.Persistence;

namespace Northgate.Api.Tests.Infrastructure;

/// <summary>
/// The API host for tests: the business clock pinned to 2026-12-05T10:00 Europe/Madrid and a
/// shared in-memory SQLite database, the same engine as production (research R-05). Program.cs
/// applies the migrations, so tests run against the real schema and its trigger.
/// </summary>
public class NorthgateApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset DefaultNow = new(2026, 12, 5, 10, 0, 0, TimeSpan.FromHours(1));

    private readonly SqliteConnection _connection;
    private readonly bool _ownsConnection;

    // Set by OnFile: each DbContext opens its own connection to this database file.
    private readonly string? _fileConnectionString;

    public NorthgateApiFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _ownsConnection = true;
    }

    private NorthgateApiFactory(SqliteConnection connection)
    {
        _connection = connection;
    }

    /// <summary>
    /// Hosts an existing open database, such as one built as R01 left it. The caller owns the
    /// connection and disposes it after this factory. (A static method, because an xUnit
    /// fixture may have only one public constructor.)
    /// </summary>
    public static NorthgateApiFactory OnExistingDatabase(SqliteConnection connection) => new(connection);

    /// <summary>
    /// Hosts a database file with a connection per request, as production runs, so concurrent
    /// requests really race (003 SC-002). The caller deletes the file after disposing this
    /// factory (call <see cref="SqliteConnection.ClearAllPools"/> first).
    /// </summary>
    public static NorthgateApiFactory OnFile(string path) =>
        new(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());

    private NorthgateApiFactory(string fileConnectionString)
    {
        _fileConnectionString = fileConnectionString;
        _connection = new SqliteConnection(fileConnectionString);
        _connection.Open();
        _ownsConnection = true;
    }

    public FakeTimeProvider Clock { get; } = new(DefaultNow);

    /// <summary>The open database connection the host uses, for plain-SQL checks.</summary>
    public SqliteConnection Connection => _connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            services.RemoveAll<DbContextOptions<QuotingDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<QuotingDbContext>>();
            services.AddDbContext<QuotingDbContext>(options => UseDatabase(options));

            services.RemoveAll<DbContextOptions<PolicyDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<PolicyDbContext>>();
            services.AddDbContext<PolicyDbContext>(options => UseDatabase(options));
        });
    }

    private void UseDatabase(DbContextOptionsBuilder options)
    {
        if (_fileConnectionString is null)
        {
            options.UseSqlite(_connection);
        }
        else
        {
            options.UseSqlite(_fileConnectionString);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _ownsConnection) { _connection.Dispose(); }
    }
}
