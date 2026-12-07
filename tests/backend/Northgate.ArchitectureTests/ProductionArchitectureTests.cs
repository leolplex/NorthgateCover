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
        var violations = ArchitectureRules.All["AR-1 contract-only access"](Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report("AR-1 contract-only access", violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_2_building_blocks_and_module_domains_use_no_framework()
    {
        var violations = ArchitectureRules.All["AR-2 pure domain"](Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report("AR-2 pure domain", violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_3_each_table_belongs_to_one_module()
    {
        var violations = ArchitectureRules.All["AR-3 table ownership"](Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report("AR-3 table ownership", violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    public void AR_3_sees_each_module_context_and_its_tables()
    {
        var contexts = ArchitectureRules.Contexts(Scope)
            .ToDictionary(context => context.FullName!, ArchitectureRules.TablesOf, StringComparer.Ordinal);

        Assert.Equal(
            new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                ["Northgate.Policy.Infrastructure.Persistence.PolicyDbContext"] = ["Policies", "PolicyVersions", "PremiumMovements"],
                ["Northgate.Quoting.Infrastructure.Persistence.QuotingDbContext"] = ["QuoteReviewRequirements", "QuoteReviews", "Quotes"],
            },
            contexts);
    }

    [Fact]
    [Trait("Spec", "002:FR-011")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_4_the_host_holds_no_business_logic()
    {
        var violations = ArchitectureRules.All["AR-4 host without logic"](Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report("AR-4 host without logic", violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    [Trait("Spec", "002:US3-AS1")]
    public void AR_5_modules_use_each_other_only_through_contracts()
    {
        var violations = ArchitectureRules.All["AR-5 module independence"](Scope);

        Assert.True(violations.Count == 0, ArchitectureRules.Report("AR-5 module independence", violations));
    }

    [Fact]
    [Trait("Spec", "002:FR-008")]
    public void The_five_rules_carry_the_names_of_the_contract()
    {
        Assert.Equal(
            ["AR-1 contract-only access", "AR-2 pure domain", "AR-3 table ownership", "AR-4 host without logic", "AR-5 module independence"],
            ArchitectureRules.All.Keys.Order(StringComparer.Ordinal));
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
