// Fixtures for the AR-3 self-test: two miniature modules whose contexts clash, placed by
// namespace under Northgate.ArchitectureTests.Fixtures.Ar3. Several namespaces in one file on
// purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using Microsoft.EntityFrameworkCore;
using Northgate.ArchitectureTests.Fixtures.Ar3.Policy.Domain;
using Northgate.ArchitectureTests.Fixtures.Ar3.Quoting.Domain;

namespace Northgate.ArchitectureTests.Fixtures.Ar3.Quoting.Domain
{
    public sealed class Quote
    {
        public int Id { get; init; }
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar3.Quoting.Infrastructure
{
    /// <summary>Owns the Quotes table.</summary>
    public sealed class QuotingFixtureContext(DbContextOptions<QuotingFixtureContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<Quote>().ToTable("Quotes");
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar3.Policy.Domain
{
    public sealed class IssuedPolicy
    {
        public int Id { get; init; }
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar3.Policy.Infrastructure
{
    /// <summary>
    /// Breaks AR-3 twice: it maps a second table named Quotes (002 US3-AS4), and it maps the
    /// Quoting module's Quote entity.
    /// </summary>
    public sealed class PolicyFixtureContext(DbContextOptions<PolicyFixtureContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<IssuedPolicy>().ToTable("Quotes");
            modelBuilder.Entity<Quote>().ToTable("QuoteCopies");
        }
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar3.Api
{
    public sealed class AuditEntry
    {
        public int Id { get; init; }
    }

    /// <summary>Breaks AR-3: the host maps a table of its own.</summary>
    public sealed class HostFixtureContext(DbContextOptions<HostFixtureContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<AuditEntry>().ToTable("AuditEntries");
    }
}
