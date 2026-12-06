using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-3 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar3SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar3";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:US3-AS4")]
    public void Shared_tables_foreign_entities_and_contexts_outside_a_module_are_reported_by_AR_3()
    {
        var violations = ArchitectureRules.TableOwnership(ArchitectureScope.Fixtures(Root));

        Assert.Equal(
        [
            $"{Root}.Api.HostFixtureContext is outside a module's infrastructure",
            $"{Root}.Policy.Infrastructure.PolicyFixtureContext -> {Root}.Quoting.Domain.Quote",
            $"table Quotes -> {Root}.Policy.Infrastructure.PolicyFixtureContext, {Root}.Quoting.Infrastructure.QuotingFixtureContext",
        ],
            violations);
        Assert.StartsWith("AR-3 table ownership:", ArchitectureRules.Report(ArchitectureRules.TableOwnershipName, violations), StringComparison.Ordinal);
    }
}
