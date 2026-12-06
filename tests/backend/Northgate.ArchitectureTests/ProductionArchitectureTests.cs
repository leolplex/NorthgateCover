using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests;

/// <summary>
/// The architecture rules hold on the production code (002 FR-008,
/// contracts/architecture-rules.md). A failure names the rule and lists each offending
/// dependency.
/// </summary>
public sealed class ProductionArchitectureTests
{
    private static ArchitectureScope Scope => ArchitectureScope.Production;

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_1_code_outside_a_module_uses_only_its_contracts_and_registration()
    {
        var violations = ArchitectureRules.ContractOnlyAccess(Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report(ArchitectureRules.ContractOnlyAccessName, violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_2_building_blocks_and_module_domains_use_no_framework()
    {
        var violations = ArchitectureRules.PureDomain(Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report(ArchitectureRules.PureDomainName, violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_3_each_table_belongs_to_one_module()
    {
        var violations = ArchitectureRules.TableOwnership(Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report(ArchitectureRules.TableOwnershipName, violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    public void AR_3_sees_the_Quoting_context_and_its_Quotes_table()
    {
        var contexts = Scope.TypesIn(Role.ModuleInfrastructure)
            .Where(type => type.IsSubclassOf(typeof(Microsoft.EntityFrameworkCore.DbContext)))
            .Select(type => type.FullName);

        Assert.Equal(["Northgate.Quoting.Infrastructure.Persistence.QuotingDbContext"], contexts);
    }

    [Fact]
    [Trait("Spec", "002:FR-011")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_4_the_host_holds_no_business_logic()
    {
        var violations = ArchitectureRules.HostWithoutLogic(Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report(ArchitectureRules.HostWithoutLogicName, violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_5_modules_use_each_other_only_through_contracts()
    {
        var violations = ArchitectureRules.ModuleIndependence(Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report(ArchitectureRules.ModuleIndependenceName, violations));
    }

    [Fact]
    [Trait("Spec", "002:EC-005")]
    public void The_rules_see_production_assemblies_only_never_tests()
    {
        Assert.Equal(
        [
            "Northgate.Api",
            "Northgate.BuildingBlocks",
            "Northgate.Quoting.Application",
            "Northgate.Quoting.Contracts",
            "Northgate.Quoting.Domain",
            "Northgate.Quoting.Infrastructure",
        ],
            Scope.Assemblies);
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    public void The_host_and_every_Quoting_part_are_placed()
    {
        var places = Scope.Dependencies.Select(d => Scope.PlaceOf(d.Source)).ToHashSet();

        Assert.Contains(new Place(Role.Host), places);
        Assert.Contains(new Place(Role.BuildingBlocks), places);
        Assert.Contains(new Place(Role.ModuleContracts, "Quoting"), places);
        Assert.Contains(new Place(Role.ModuleDomain, "Quoting"), places);
        Assert.Contains(new Place(Role.ModuleApplication, "Quoting"), places);
        Assert.Contains(new Place(Role.ModuleInfrastructure, "Quoting"), places);
    }
}
