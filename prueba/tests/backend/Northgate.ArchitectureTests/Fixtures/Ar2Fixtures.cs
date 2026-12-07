// Fixtures for the AR-2 self-test, placed by namespace under
// Northgate.ArchitectureTests.Fixtures.Ar2. Several namespaces in one file on purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using System.Data.Common;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Northgate.ArchitectureTests.Fixtures.Ar2.BuildingBlocks.Rating;

namespace Northgate.ArchitectureTests.Fixtures.Ar2.BuildingBlocks.Rating
{
    /// <summary>Allowed: plain .NET only.</summary>
    public static class PureRule
    {
        public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.ToEven);
    }

    /// <summary>Breaks AR-2: a building block that parses JSON itself.</summary>
    public static class JsonRateReader
    {
        public static decimal Read(string json) => JsonSerializer.Deserialize<decimal>(json);
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar2.Quoting.Domain
{
    /// <summary>Allowed: uses a building block.</summary>
    public static class PureDomainRule
    {
        public static decimal Price(decimal value) => PureRule.Round(value);
    }

    /// <summary>Breaks AR-2: a domain type that uses an EF Core type (002 US3-AS3).</summary>
    public static class PersistenceAwareDomainRule
    {
        public static bool Save(DbContext context) => context.ChangeTracker.HasChanges();
    }

    /// <summary>Breaks AR-2: a domain type that answers HTTP.</summary>
    public static class WebAwareDomainRule
    {
        public static IResult Reject() => Results.BadRequest();
    }

    /// <summary>Breaks AR-2: a domain type that reads ADO.NET or calls HTTP.</summary>
    public static class IoAwareDomainRule
    {
        public static string Database(DbConnection connection) => connection.Database;

        public static Task<string> Fetch(HttpClient client) => client.GetStringAsync(new Uri("https://example.invalid/"));
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar2.Quoting.Infrastructure
{
    /// <summary>Allowed: infrastructure may use frameworks.</summary>
    public static class Persistence
    {
        public static bool Save(DbContext context) => context.ChangeTracker.HasChanges();
    }
}
