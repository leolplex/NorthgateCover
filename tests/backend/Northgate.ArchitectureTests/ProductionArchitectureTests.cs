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
        var context = Assert.Single(ArchitectureRules.Contexts(Scope));

        Assert.Equal("Northgate.Quoting.Infrastructure.Persistence.QuotingDbContext", context.FullName);
        Assert.Equal(["Quotes"], ArchitectureRules.TablesOf(context));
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
    public void The_rules_see_every_project_under_src_backend_and_no_test_project()
    {
        Assert.Equal(ArchitectureScope.ProductionProjectNames, Scope.Assemblies);
        Assert.Contains("Northgate.Api", Scope.Assemblies);
        Assert.Contains("Northgate.Quoting.Domain", Scope.Assemblies);
        Assert.DoesNotContain(Scope.Assemblies, name => name.EndsWith(".Tests", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    public void Every_production_project_has_a_place_so_no_rule_passes_by_skipping_it()
    {
        var unplaced = Scope.Assemblies.Where(name => ArchitectureScope.PlaceOfAssembly(name).Role == Role.None).ToList();

        Assert.Empty(unplaced);
    }

    [Fact]
    [Trait("Spec", "002:FR-009")]
    public void Placing_by_namespace_as_the_fixtures_do_agrees_with_placing_by_assembly()
    {
        var disagreements = Scope.Types
            .Where(type => type.Namespace?.StartsWith("Northgate.", StringComparison.Ordinal) == true)
            .Where(type => ArchitectureScope.PlaceOfLogicalName(type.Namespace!["Northgate.".Length..]) != Scope.PlaceOf(type))
            .Select(type => type.FullName)
            .ToList();

        Assert.Empty(disagreements);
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
