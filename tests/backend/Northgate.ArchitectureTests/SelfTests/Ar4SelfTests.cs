using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-4 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar4SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar4";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:US3-AS5")]
    public void A_host_that_prices_or_runs_use_cases_itself_is_reported_by_AR_4()
    {
        var violations = ArchitectureRules.HostWithoutLogic(ArchitectureScope.Fixtures(Root));

        Assert.Equal(
        [
            $"{Root}.Api.PricingEndpoint -> {Root}.BuildingBlocks.Rating.PremiumCalculator",
            $"{Root}.Api.UseCaseEndpoint -> {Root}.Quoting.Application.QuoteUseCase",
        ],
            violations);
        Assert.StartsWith("AR-4 host without logic:", ArchitectureRules.Report(ArchitectureRules.HostWithoutLogicName, violations), StringComparison.Ordinal);
    }
}
