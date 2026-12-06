using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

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
    public const string TableOwnershipName = "AR-3 table ownership";
    public const string HostWithoutLogicName = "AR-4 host without logic";
    public const string ModuleIndependenceName = "AR-5 module independence";

    /// <summary>Building-block types that carry business rules, as opposed to value types.</summary>
    private static readonly string[] _ruleBearingBuildingBlocks = ["PremiumCalculator", "RateTable", "BusinessCalendar"];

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

    /// <summary>
    /// AR-3: every table is mapped by one module's DbContext only, and every entity a context
    /// maps belongs to that context's module. Each DbContext in a module's infrastructure is
    /// built with SQLite options (no connection is opened) and read from its EF model.
    /// Violations read "table T -> ContextA, ContextB" or "Context -> Entity".
    /// </summary>
    public static IReadOnlyList<string> TableOwnership(ArchitectureScope scope)
    {
        var mappings = scope.TypesIn(Role.ModuleInfrastructure)
            .Where(type => type is { IsAbstract: false } && type.IsSubclassOf(typeof(DbContext)))
            .SelectMany(context => EntitiesOf(context).Select(entity => (Context: context, Entity: entity)))
            .ToList();

        var sharedTables = mappings
            .Where(m => m.Entity.GetTableName() is not null)
            .GroupBy(m => m.Entity.GetSchemaQualifiedTableName()!, StringComparer.OrdinalIgnoreCase)
            .Select(table => (Table: table.Key, Contexts: table.Select(m => m.Context.FullName!).Distinct().Order(StringComparer.Ordinal).ToList()))
            .Where(table => table.Contexts.Count > 1)
            .Select(table => $"table {table.Table} -> {string.Join(", ", table.Contexts)}");

        var foreignEntities = mappings
            .Where(m => scope.PlaceOf(m.Entity.ClrType).Module != scope.PlaceOf(m.Context).Module)
            .Select(m => $"{m.Context.FullName} -> {m.Entity.ClrType.FullName}");

        return [.. sharedTables.Concat(foreignEntities).Distinct().Order(StringComparer.Ordinal)];
    }

    /// <summary>
    /// AR-4: no host type depends on a module's domain or application types, or on a
    /// rule-bearing building block. Contracts, the value types they expose (BusinessType,
    /// PremiumBreakdown), registration entry points and frameworks are allowed.
    /// </summary>
    public static IReadOnlyList<string> HostWithoutLogic(ArchitectureScope scope) =>
        Violations(scope, (source, target, targetPlace) =>
            source.Role == Role.Host
            && (targetPlace.Role is Role.ModuleDomain or Role.ModuleApplication
                || (targetPlace.Role == Role.BuildingBlocks && _ruleBearingBuildingBlocks.Contains(target.Name))));

    /// <summary>AR-5: no module type depends on another module's types except its contracts.</summary>
    public static IReadOnlyList<string> ModuleIndependence(ArchitectureScope scope) =>
        Violations(scope, (source, _, targetPlace) =>
            source.IsModule
            && targetPlace.IsModule
            && targetPlace.Module != source.Module
            && targetPlace.Role != Role.ModuleContracts);

    public static string Report(string rule, IReadOnlyList<string> violations) =>
        $"{rule}:\n  " + string.Join("\n  ", violations);

    private static List<IEntityType> EntitiesOf(Type contextType)
    {
        var empty = (DbContextOptions)Activator.CreateInstance(typeof(DbContextOptions<>).MakeGenericType(contextType))!;
        var options = new DbContextOptionsBuilder(empty).UseSqlite("Data Source=:memory:").Options;
        using var context = (DbContext)Activator.CreateInstance(contextType, options)!;
        return [.. context.Model.GetEntityTypes()];
    }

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
