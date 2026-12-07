// Fixtures for the AR-1 self-test: a miniature host and Quoting module, placed by namespace
// under Northgate.ArchitectureTests.Fixtures.Ar1. Several namespaces in one file on purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Application;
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

namespace Northgate.ArchitectureTests.Fixtures.Ar1.Quoting.Application
{
    public static class QuoteUseCase
    {
        public static int Run() => 1;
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

    /// <summary>Breaks AR-1: runs a use case without the module's contracts.</summary>
    public static class ApplicationCallingEndpoint
    {
        public static int Handle() => QuoteUseCase.Run();
    }

    /// <summary>Breaks AR-1: names a domain type only as a generic argument, inside a method body.</summary>
    public static class GenericOnlyEndpoint
    {
        public static int Handle() => new List<Quote>().Count;
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar1.Policy.Application
{
    /// <summary>Breaks AR-1 from outside the host: another module reaches Quoting's domain.</summary>
    public static class IssuePolicy
    {
        public static int Handle(Quote quote) => quote.Value;
    }
}
