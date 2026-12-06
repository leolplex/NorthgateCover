// Fixtures for the AR-1 self-test: a miniature host and Quoting module, placed by namespace
// under Northgate.ArchitectureTests.Fixtures.Ar1. Several namespaces in one file on purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Contracts;
using Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Domain;
using Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Infrastructure;

namespace Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Contracts
{
    public interface IQuotingModule
    {
        int Count();
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Domain
{
    public sealed class Quote
    {
        public int Value { get; init; }
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Infrastructure
{
    public static class QuotingModuleRegistration
    {
        public static int AddQuotingModule() => 1;
    }

    public sealed class QuotingDbContext
    {
        public int Rows { get; init; }
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar1.Api
{
    /// <summary>Allowed: the module's contracts and its registration entry point.</summary>
    public static class CompliantEndpoint
    {
        public static int Handle(IQuotingModule quoting) =>
            quoting.Count() + QuotingModuleRegistration.AddQuotingModule();
    }

    /// <summary>Breaks AR-1: calls a Quoting domain type (002 US3-AS2).</summary>
    public static class DomainCallingEndpoint
    {
        public static int Handle() => new Quote { Value = 1 }.Value;
    }

    /// <summary>Breaks AR-1: reaches the module's persistence.</summary>
    public static class PersistenceCallingEndpoint
    {
        public static int Handle(QuotingDbContext db) => db.Rows;
    }
}
