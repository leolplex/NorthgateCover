using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-5 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar5SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar5";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:FR-008")]
    public void A_module_using_another_modules_domain_is_reported_by_AR_5()
    {
        var violations = ArchitectureRules.ModuleIndependence(ArchitectureScope.Fixtures(Root));

        Assert.Equal([$"{Root}.Policy.Domain.Policy -> {Root}.Quoting.Domain.Quote"], violations);
        Assert.StartsWith("AR-5 module independence:", ArchitectureRules.Report(ArchitectureRules.ModuleIndependenceName, violations), StringComparison.Ordinal);
    }
}
