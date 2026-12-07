using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Northgate.ArchitectureTests.Rules;

/// <summary>Where a type sits in the modular monolith (contracts/architecture-rules.md, Scope).</summary>
public enum Role
{
    /// <summary>Framework, system or test code: no rule applies to it as a source.</summary>
    None,
    Host,
    BuildingBlocks,
    ModuleContracts,
    ModuleDomain,
    ModuleApplication,
    ModuleInfrastructure,
}

/// <summary>A type's place: its role and, for a module part, the module's name.</summary>
public readonly record struct Place(Role Role, string? Module = null)
{
    public bool IsModule => Module is not null;
}

/// <summary>A type as the rules see it, from either ArchUnitNET or the IL scan.</summary>
public sealed record TypeName(string Assembly, string Namespace, string Name, string FullName);

/// <summary>One type using another.</summary>
public sealed record Dependency(TypeName Source, TypeName Target);

/// <summary>
/// The types the rules look at, how each is placed, and every dependency between them.
/// Production code is placed by assembly (Northgate.Api is the host, including Program in the
/// global namespace; Northgate.&lt;Module&gt;.&lt;Part&gt; is a module part). Self-test fixtures live
/// in the test assembly and are placed by namespace under a root that mirrors production names
/// (&lt;root&gt;.Api, &lt;root&gt;.BuildingBlocks, &lt;root&gt;.Quoting.Domain). Test assemblies are never
/// part of the production scope (002 EC-005).
/// <para>
/// Dependencies are ArchUnitNET's (signatures, fields, attributes, bodies) plus a Mono.Cecil
/// scan of every method body. ArchUnitNET drops some compiler-generated methods, among them the
/// top-level Main of Program.cs; the scan credits such code to the type that declares it.
/// </para>
/// </summary>
public sealed class ArchitectureScope
{
    private static readonly Dictionary<string, Role> _parts = new(StringComparer.Ordinal)
    {
        ["Contracts"] = Role.ModuleContracts,
        ["Domain"] = Role.ModuleDomain,
        ["Application"] = Role.ModuleApplication,
        ["Infrastructure"] = Role.ModuleInfrastructure,
    };

    private readonly Func<TypeName, string?> _logicalName;
    private readonly IReadOnlyList<System.Reflection.Assembly> _assemblies;

    private ArchitectureScope(IReadOnlyList<System.Reflection.Assembly> assemblies, Func<TypeName, string?> logicalName)
    {
        _logicalName = logicalName;
        _assemblies = assemblies;
        Assemblies = [.. assemblies.Select(a => a.GetName().Name!).Order(StringComparer.Ordinal)];
        Dependencies = [.. ArchUnitDependencies(assemblies).Concat(IlDependencies(assemblies))
            .Where(d => PlaceOf(d.Source).Role != Role.None)
            .Distinct()];
    }

    /// <summary>
    /// The production assemblies: one per project under src/backend, found on disk, so a new
    /// module (Policy in R02) is in scope as soon as its projects exist, without editing this
    /// file. Test projects live under tests/ and are never included (002 EC-005).
    /// </summary>
    public static ArchitectureScope Production { get; } = new(
        [.. ProductionProjects().Select(LoadProductionAssembly)],
        type => LogicalName(type.Assembly));

    /// <summary>The assembly names of the projects under src/backend (each project's file name).</summary>
    public static IReadOnlyList<string> ProductionProjectNames => [.. ProductionProjects().Select(path => Path.GetFileNameWithoutExtension(path)!).Order(StringComparer.Ordinal)];

    /// <summary>The place an assembly name gives its types, for production placement by assembly.</summary>
    public static Place PlaceOfAssembly(string assemblyName) => PlaceOfLogicalName(LogicalName(assemblyName));

    public IReadOnlyList<string> Assemblies { get; }

    /// <summary>Every dependency whose source has a place.</summary>
    public IReadOnlyList<Dependency> Dependencies { get; }

    /// <summary>The fixtures under one namespace root of the test assembly.</summary>
    public static ArchitectureScope Fixtures(string root)
    {
        var prefix = root + ".";
        return new ArchitectureScope(
            [typeof(ArchitectureScope).Assembly],
            type => type.Namespace.StartsWith(prefix, StringComparison.Ordinal) ? type.Namespace[prefix.Length..] : null);
    }

    public Place PlaceOf(TypeName type) => PlaceOfLogicalName(_logicalName(type));

    /// <summary>"Api" is the host, "BuildingBlocks[.x]" the building blocks, "M.Part[.x]" a module part.</summary>
    public static Place PlaceOfLogicalName(string? logicalName)
    {
        var segments = logicalName?.Split('.');
        if (segments is null) { return default; }
        if (segments[0] == "Api") { return new Place(Role.Host); }
        if (segments[0] == "BuildingBlocks") { return new Place(Role.BuildingBlocks); }
        return segments.Length >= 2 && _parts.TryGetValue(segments[1], out var part)
            ? new Place(part, segments[0])
            : default;
    }

    public Place PlaceOf(System.Type type) =>
        PlaceOf(new TypeName(type.Assembly.GetName().Name!, type.Namespace ?? "", type.Name, type.FullName ?? type.Name));

    /// <summary>Every type of the scope's assemblies, public or not.</summary>
    public IEnumerable<System.Type> Types => _assemblies.SelectMany(a => a.GetTypes());

    /// <summary>The loaded types placed in a role, for rules that inspect types at run time (AR-3).</summary>
    public IEnumerable<System.Type> TypesIn(Role role) => Types.Where(type => PlaceOf(type).Role == role);

    private static string? LogicalName(string assemblyName) =>
        assemblyName.StartsWith("Northgate.", StringComparison.Ordinal) ? assemblyName["Northgate.".Length..] : null;

    private static IEnumerable<string> ProductionProjects() =>
        Directory.EnumerateFiles(RepoFiles.Path("src/backend"), "*.csproj", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>
    /// A project this test project references loads by name; any other is read from its build
    /// output in the same configuration (dotnet test --solution builds every project).
    /// </summary>
    private static System.Reflection.Assembly LoadProductionAssembly(string project)
    {
        var name = Path.GetFileNameWithoutExtension(project);
        try
        {
            return System.Reflection.Assembly.Load(new System.Reflection.AssemblyName(name));
        }
        catch (FileNotFoundException)
        {
            var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
            var output = Path.Combine(Path.GetDirectoryName(project)!, "bin", configuration, "net10.0", name + ".dll");
            return File.Exists(output)
                ? System.Reflection.Assembly.LoadFrom(output)
                : throw new InvalidOperationException($"{name} is not built: expected {output}. Build the solution first.");
        }
    }

    private static IEnumerable<Dependency> ArchUnitDependencies(IReadOnlyList<System.Reflection.Assembly> assemblies)
    {
        var architecture = new ArchLoader().LoadAssemblies([.. assemblies]).Build();
        return architecture.Types.SelectMany(type =>
            type.Dependencies.Select(d => new Dependency(Name(type), Name(d.Target))));
    }

    private static TypeName Name(IType type) =>
        // Generic parameters and some compiler-made types have no assembly or namespace.
        new(type.Assembly?.Name.Split(',')[0] ?? "", type.Namespace?.FullName ?? "", type.Name, type.FullName);

    private static IEnumerable<Dependency> IlDependencies(IReadOnlyList<System.Reflection.Assembly> assemblies)
    {
        foreach (var assembly in assemblies)
        {
            using var module = ModuleDefinition.ReadModule(assembly.Location);
            foreach (var type in module.GetTypes())
            {
                var source = Name(Owner(type));
                foreach (var method in type.Methods.Where(m => m.HasBody))
                {
                    foreach (var target in method.Body.Instructions.SelectMany(Targets).SelectMany(WithGenericArguments))
                    {
                        yield return new Dependency(source, Name(target));
                    }
                }
            }
        }
    }

    /// <summary>Compiler-generated types (closures, state machines) count as their declaring type.</summary>
    private static TypeDefinition Owner(TypeDefinition type)
    {
        while (type.DeclaringType is not null && type.Name.StartsWith('<'))
        {
            type = type.DeclaringType;
        }
        return type;
    }

    /// <summary>A type and, for List&lt;Quote&gt; and the like, every type argument in it.</summary>
    private static IEnumerable<TypeReference> WithGenericArguments(TypeReference type)
    {
        yield return type;
        if (type is GenericInstanceType generic)
        {
            foreach (var argument in generic.GenericArguments.SelectMany(WithGenericArguments))
            {
                yield return argument;
            }
        }
    }

    private static IEnumerable<TypeReference> Targets(Instruction instruction)
    {
        switch (instruction.Operand)
        {
            case TypeReference type:
                yield return type;
                break;
            case GenericInstanceMethod method:
                yield return method.DeclaringType;
                foreach (var argument in method.GenericArguments) { yield return argument; }
                break;
            case MemberReference member when member.DeclaringType is not null:
                yield return member.DeclaringType;
                break;
            default:
                break;
        }
    }

    private static TypeName Name(TypeReference type)
    {
        var element = type.GetElementType();
        var outermost = element;
        while (outermost.DeclaringType is not null) { outermost = outermost.DeclaringType; }
        var assembly = element.Scope switch
        {
            AssemblyNameReference reference => reference.Name,
            ModuleDefinition definition => definition.Assembly.Name.Name,
            _ => element.Scope?.Name ?? "",
        };
        return new TypeName(assembly, outermost.Namespace, element.Name, element.FullName.Replace('/', '+'));
    }
}
