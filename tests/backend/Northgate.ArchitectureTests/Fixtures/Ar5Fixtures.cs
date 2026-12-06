// Fixtures for the AR-5 self-test: two miniature modules, placed by namespace under
// Northgate.ArchitectureTests.Fixtures.Ar5. Several namespaces in one file on purpose.
#pragma warning disable IDE0161 // file-scoped namespace
using Northgate.ArchitectureTests.Fixtures.Ar5.Quoting.Contracts;
using Northgate.ArchitectureTests.Fixtures.Ar5.Quoting.Domain;

namespace Northgate.ArchitectureTests.Fixtures.Ar5.Quoting.Contracts
{
    public interface IQuotingModule
    {
        string Find(string reference);
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar5.Quoting.Domain
{
    public sealed class Quote
    {
        public string Reference { get; init; } = "";
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar5.Policy.Application
{
    /// <summary>Allowed: another module's contracts.</summary>
    public static class IssuePolicy
    {
        public static string Handle(IQuotingModule quoting) => quoting.Find("Q-000001");
    }
}

namespace Northgate.ArchitectureTests.Fixtures.Ar5.Policy.Domain
{
    /// <summary>Breaks AR-5: a Policy domain type uses a Quoting domain type.</summary>
    public sealed class Policy
    {
        public static string ReferenceOf(Quote quote) => quote.Reference;
    }
}
