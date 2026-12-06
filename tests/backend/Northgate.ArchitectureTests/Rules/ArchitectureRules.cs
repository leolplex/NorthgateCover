using System.Reflection;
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

    /// <summary>
    /// Every rule by its stable name: the one place a name is paired with its check. Self-tests
    /// and production tests look rules up here by the literal name, so a name paired with the
    /// wrong check fails the self-test written for that name.
    /// </summary>
    public static IReadOnlyDictionary<string, Func<ArchitectureScope, IReadOnlyList<string>>> All { get; } =
        new Dictionary<string, Func<ArchitectureScope, IReadOnlyList<string>>>(StringComparer.Ordinal)
        {
            [ContractOnlyAccessName] = ContractOnlyAccess,
            [PureDomainName] = PureDomain,
            [TableOwnershipName] = TableOwnership,
            [HostWithoutLogicName] = HostWithoutLogic,
            [ModuleIndependenceName] = ModuleIndependence,
        };
    /// <summary>
    /// The only building-block types the host may use: the value types Quoting.Contracts exposes.
    /// An allow-list, so a renamed or new building block is forbidden until it is listed here and
    /// in contracts/architecture-rules.md.
    /// </summary>
    private static readonly string[] _contractValueTypes = ["BusinessType", "PremiumBreakdown"];

    /// <summary>
    /// Web, persistence and protocol frameworks (contracts/architecture-rules.md, Scope),
    /// including the BCL's own: ADO.NET, HttpClient and System.Text.Json.
    /// </summary>
    private static readonly string[] _frameworks =
    [
        "Microsoft.AspNetCore",
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Extensions.Hosting",
        "ModelContextProtocol",
        "System.Data",
        "System.Net.Http",
        "System.Text.Json",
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
    /// AR-3: every table is mapped by one module's DbContext only, every entity a context maps
    /// belongs to that context's module, and no DbContext lives outside a module's
    /// infrastructure. Every DbContext in the scope is built with SQLite options (no connection
    /// is opened) and read from its EF model. Violations read "table T -> ContextA, ContextB",
    /// "Context -> Entity" or "Context is outside a module's infrastructure".
    /// </summary>
    public static IReadOnlyList<string> TableOwnership(ArchitectureScope scope)
    {
        var contexts = Contexts(scope);
        var mappings = contexts
            .SelectMany(context => EntitiesOf(context).Select(entity => (Context: context, Entity: entity)))
            .ToList();

        var misplacedContexts = contexts
            .Where(context => scope.PlaceOf(context).Role != Role.ModuleInfrastructure)
            .Select(context => $"{context.FullName} is outside a module's infrastructure");

        var sharedTables = mappings
            .Where(m => m.Entity.GetTableName() is not null)
            .GroupBy(m => m.Entity.GetSchemaQualifiedTableName()!, StringComparer.OrdinalIgnoreCase)
            .Select(table => (Table: table.Key, Contexts: table.Select(m => m.Context.FullName!).Distinct().Order(StringComparer.Ordinal).ToList()))
            .Where(table => table.Contexts.Count > 1)
            .Select(table => $"table {table.Table} -> {string.Join(", ", table.Contexts)}");

        var foreignEntities = mappings
            .Where(m => scope.PlaceOf(m.Entity.ClrType).Module != scope.PlaceOf(m.Context).Module)
            .Select(m => $"{m.Context.FullName} -> {m.Entity.ClrType.FullName}");

        return [.. sharedTables.Concat(foreignEntities).Concat(misplacedContexts).Distinct().Order(StringComparer.Ordinal)];
    }

    /// <summary>Every DbContext the scope holds, wherever it is placed.</summary>
    public static IReadOnlyList<Type> Contexts(ArchitectureScope scope) =>
        [.. scope.Types.Where(type => type is { IsAbstract: false }
            && type.IsSubclassOf(typeof(DbContext))
            && scope.PlaceOf(type).Role != Role.None)];

    /// <summary>The table names a context maps, sorted.</summary>
    public static IReadOnlyList<string> TablesOf(Type contextType) =>
        [.. EntitiesOf(contextType).Select(entity => entity.GetSchemaQualifiedTableName()).OfType<string>().Order(StringComparer.Ordinal)];

    /// <summary>
    /// AR-4: no host type depends on a module's domain or application types, or on any building
    /// block other than the value types the contracts expose (BusinessType, PremiumBreakdown).
    /// Contracts, registration entry points and frameworks are allowed. Because C# copies a
    /// public const into its callers and leaves no dependency to see, a visible public const in
    /// a building block or a module's domain or application is also a violation
    /// ("Type.Field is a public const").
    /// </summary>
    public static IReadOnlyList<string> HostWithoutLogic(ArchitectureScope scope) =>
        [.. Violations(scope, (source, target, targetPlace) =>
                source.Role == Role.Host
                && (targetPlace.Role is Role.ModuleDomain or Role.ModuleApplication
                    || (targetPlace.Role == Role.BuildingBlocks && !_contractValueTypes.Contains(target.Name))))
            .Concat(PublicConstants(scope))
            .Order(StringComparer.Ordinal)];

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

    private static IEnumerable<string> PublicConstants(ArchitectureScope scope) =>
        scope.Types
            .Where(type => type is { IsVisible: true, IsEnum: false }
                && scope.PlaceOf(type).Role is Role.BuildingBlocks or Role.ModuleDomain or Role.ModuleApplication)
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                // A const decimal compiles to a static readonly field marked [DecimalConstant],
                // and callers inline it like any other const.
                .Where(field => field.IsLiteral || field.IsDefined(typeof(System.Runtime.CompilerServices.DecimalConstantAttribute)))
                .Select(field => $"{type.FullName}.{field.Name} is a public const"));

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
