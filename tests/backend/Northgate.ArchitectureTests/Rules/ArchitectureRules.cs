namespace Northgate.ArchitectureTests.Rules;

/// <summary>
/// The architecture rules of 002 FR-008 (contracts/architecture-rules.md). Each rule is a
/// function of a scope that returns its violations as "Source -> Target" lines, sorted; an empty
/// list means the rule holds. <see cref="Report"/> builds the failure message that names the rule.
/// </summary>
public static class ArchitectureRules
{
    public const string ContractOnlyAccessName = "AR-1 contract-only access";
    public const string PureDomainName = "AR-2 pure domain";

    /// <summary>Web, persistence and protocol frameworks (contracts/architecture-rules.md, Scope).</summary>
    private static readonly string[] _frameworks =
    [
        "Microsoft.AspNetCore",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Extensions.Hosting",
        "ModelContextProtocol",
    ];

    /// <summary>
    /// AR-1: code outside module M depends on none of M's application, domain or infrastructure
    /// types, except M's registration entry point, &lt;M&gt;ModuleRegistration in its infrastructure.
    /// </summary>
    public static IReadOnlyList<string> ContractOnlyAccess(ArchitectureScope scope) =>
        Violations(scope, (source, target, targetType) =>
            targetType is { IsModule: true, Role: not Role.ModuleContracts }
            && source.Module != targetType.Module
            && !IsRegistrationEntryPoint(target, targetType));

    /// <summary>AR-2: no building-block or module-domain type depends on a framework type.</summary>
    public static IReadOnlyList<string> PureDomain(ArchitectureScope scope) =>
        Violations(scope, (source, target, _) =>
            source.Role is Role.BuildingBlocks or Role.ModuleDomain && IsFramework(target));

    public static string Report(string rule, IReadOnlyList<string> violations) =>
        $"{rule}:\n  " + string.Join("\n  ", violations);

    private static bool IsRegistrationEntryPoint(TypeName target, Place place) =>
        place.Role == Role.ModuleInfrastructure && target.Name == $"{place.Module}ModuleRegistration";

    private static bool IsFramework(TypeName target) =>
        _frameworks.Any(prefix =>
            target.Namespace == prefix
            || target.Namespace.StartsWith(prefix + ".", StringComparison.Ordinal));

    private static List<string> Violations(ArchitectureScope scope, Func<Place, TypeName, Place, bool> breaks) =>
        [.. scope.Dependencies
            .Where(d => breaks(scope.PlaceOf(d.Source), d.Target, scope.PlaceOf(d.Target)))
            .Select(d => $"{d.Source.FullName} -> {d.Target.FullName}")
            .Distinct()
            .Order(StringComparer.Ordinal)];
}
