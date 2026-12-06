using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-1 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar1SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar1";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:US3-AS2")]
    public void Host_code_calling_module_internals_is_reported_by_AR_1()
    {
        var violations = ArchitectureRules.ContractOnlyAccess(ArchitectureScope.Fixtures(Root));

        Assert.Equal(
        [
            $"{Root}.Api.DomainCallingEndpoint -> {Root}.Quoting.Domain.Quote",
            $"{Root}.Api.PersistenceCallingEndpoint -> {Root}.Quoting.Infrastructure.QuotingDbContext",
        ],
            violations);
        Assert.StartsWith("AR-1 contract-only access:", ArchitectureRules.Report(ArchitectureRules.ContractOnlyAccessName, violations), StringComparison.Ordinal);
    }
}
