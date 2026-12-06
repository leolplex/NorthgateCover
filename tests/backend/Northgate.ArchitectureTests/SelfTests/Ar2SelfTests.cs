using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.SelfTests;

/// <summary>AR-2 can fail: it reports exactly the fixtures written to break it (002 FR-009).</summary>
public sealed class Ar2SelfTests
{
    private const string Root = "Northgate.ArchitectureTests.Fixtures.Ar2";

    [Fact]
    [Trait("Spec", "002:FR-009")]
    [Trait("Spec", "002:US3-AS3")]
    public void Domain_and_building_block_code_using_web_persistence_or_protocol_frameworks_is_reported_by_AR_2()
    {
        var violations = ArchitectureRules.PureDomain(ArchitectureScope.Fixtures(Root));

        Assert.Equal(
        [
            $"{Root}.BuildingBlocks.Rating.JsonRateReader -> System.Text.Json.JsonSerializer",
            $"{Root}.Quoting.Domain.IoAwareDomainRule -> System.Data.Common.DbConnection",
            $"{Root}.Quoting.Domain.IoAwareDomainRule -> System.Net.Http.HttpClient",
            $"{Root}.Quoting.Domain.PersistenceAwareDomainRule -> Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker",
            $"{Root}.Quoting.Domain.PersistenceAwareDomainRule -> Microsoft.EntityFrameworkCore.DbContext",
            $"{Root}.Quoting.Domain.WebAwareDomainRule -> Microsoft.AspNetCore.Http.IResult",
            $"{Root}.Quoting.Domain.WebAwareDomainRule -> Microsoft.AspNetCore.Http.Results",
        ],
            violations);
        Assert.StartsWith("AR-2 pure domain:", ArchitectureRules.Report(ArchitectureRules.PureDomainName, violations), StringComparison.Ordinal);
    }
}
