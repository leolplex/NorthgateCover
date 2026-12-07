using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-4 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar4SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar4";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:US3-AS5")]
    public void A_host_that_uses_domain_application_or_rule_bearing_types_is_reported_by_AR_4()
    {
        var violations = ArchitectureRules.All["AR-4 host without logic"](ArchitectureScope.Fixtures(Root));

        Assert.Equal(
        [
            $"{Root}.Api.DateWindowEndpoint -> {Root}.BuildingBlocks.Rating.DateWindow",
            $"{Root}.Api.DomainEndpoint -> {Root}.Quoting.Domain.Quote",
            $"{Root}.Api.PricingEndpoint -> {Root}.BuildingBlocks.Rating.PremiumCalculator",
            $"{Root}.Api.UseCaseEndpoint -> {Root}.Quoting.Application.QuoteUseCase",
            $"{Root}.Api.WindowEndpoint -> {Root}.BuildingBlocks.Calendar.BusinessCalendar",
            $"{Root}.BuildingBlocks.Rating.PremiumCalculator.MinimumPremium is a public const",
        ],
            violations);
        Assert.StartsWith("AR-4 host without logic:", ArchitectureRules.Report("AR-4 host without logic", violations), StringComparison.Ordinal);
    }
}
