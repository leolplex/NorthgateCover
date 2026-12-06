using System.Collections;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// No R01 test is lost while the code moves into modules (002 FR-004). Every backend test
/// project's built assembly is read as metadata (never loaded) and its [Fact]/[Theory] methods
/// are compared, as Class.Method without namespace, with the list recorded on R01 in
/// tests/scenarios/r01-baseline-tests.json. `dotnet test --solution` builds every test project
/// before running any, so the assemblies read here are current. The baseline methods must also
/// still yield at least the recorded number of test cases: one per [Fact], one per [InlineData],
/// and one per row of a [MemberData] source, so dropping a data row is caught too. Counting the
/// [MemberData] rows needs the assemblies that hold baseline methods loaded, to call the source.
/// </summary>
public sealed class BaselineTestsPresentTests
{
    private const string FileName = "r01-baseline-tests.json";

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>A test method: "Class.Method" as recorded, and where to find it.</summary>
    private sealed record TestMethod(string Name, string AssemblyPath, string TypeFullName, string Method);

    private sealed record Baseline(
        string Description,
        IReadOnlyList<string> Spec,
        int MethodCount,
        int TestCaseCount,
        IReadOnlyList<string> Tests);

    [Fact]
    [Trait("Spec", "002:FR-004")]
    [Trait("Spec", "002:US1-AS1")]
    [Trait("Spec", "002:SC-001")]
    public void Every_baseline_test_method_is_still_present()
    {
        var methods = CurrentTestMethods();
        var current = methods.Select(m => m.Name).ToList();

        if (GoldenFiles.IsWriting)
        {
            var baseline = new Baseline(
                "Backend test methods of R01 (Class.Method, without namespace), recorded before the 002 restructure. "
                + "testCaseCount is the total that dotnet test reported on R01, theory cases included (002 quickstart step 1).",
                ["002:FR-004", "002:US1-AS1", "002:SC-001"],
                current.Count,
                156,
                current);
            GoldenFiles.WriteAndFail(FileName, JsonSerializer.Serialize(baseline, _json) + "\n");
        }

        var recorded = JsonSerializer.Deserialize<Baseline>(GoldenFiles.Read(FileName), _json)
            ?? throw new InvalidOperationException($"Empty {FileName}");
        var missing = recorded.Tests.Except(current, StringComparer.Ordinal).ToList();

        Assert.True(missing.Count == 0, "Baseline tests missing:\n  " + string.Join("\n  ", missing));
        Assert.True(
            current.Count >= recorded.MethodCount,
            $"{current.Count} test methods, fewer than the {recorded.MethodCount} of the baseline.");

        var baselineNames = recorded.Tests.ToHashSet(StringComparer.Ordinal);
        var cases = methods.Where(m => baselineNames.Contains(m.Name)).Sum(CaseCount);
        Assert.True(
            cases >= recorded.TestCaseCount,
            $"The baseline methods yield {cases} test cases, fewer than the {recorded.TestCaseCount} of R01.");
    }

    private static int CaseCount(TestMethod test)
    {
        var type = Assembly.LoadFrom(test.AssemblyPath).GetType(test.TypeFullName, throwOnError: true)!;
        var method = type.GetMethod(test.Method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            ?? throw new InvalidOperationException($"{test.Name} not found in {test.AssemblyPath}");
        var attributes = method.GetCustomAttributesData();
        var inline = attributes.Count(a => a.AttributeType.FullName == "Xunit.InlineDataAttribute");
        var member = attributes
            .Where(a => a.AttributeType.FullName == "Xunit.MemberDataAttribute")
            .Sum(a => MemberDataRows(a, type));
        return Math.Max(1, inline + member);
    }

    private static int MemberDataRows(CustomAttributeData attribute, Type declaringType)
    {
        var name = (string)attribute.ConstructorArguments[0].Value!;
        var source = attribute.NamedArguments.FirstOrDefault(a => a.MemberName == "MemberType").TypedValue.Value as Type ?? declaringType;
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        var data = source.GetProperty(name, Flags)?.GetValue(null)
            ?? source.GetField(name, Flags)?.GetValue(null)
            ?? source.GetMethod(name, Flags, Type.EmptyTypes)?.Invoke(null, null)
            ?? throw new InvalidOperationException($"MemberData source {source.Name}.{name} not found");
        return ((IEnumerable)data).Cast<object>().Count();
    }

    private static List<TestMethod> CurrentTestMethods()
    {
        var outputDir = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        var framework = outputDir.Name;
        var configuration = outputDir.Parent!.Name;
        var testsRoot = Path.Combine(GoldenFiles.RepoRoot, "tests", "backend");

        var methods = new List<TestMethod>();
        foreach (var project in Directory.EnumerateFiles(testsRoot, "*.csproj", SearchOption.AllDirectories))
        {
            var name = Path.GetFileNameWithoutExtension(project);
            var assembly = Path.Combine(Path.GetDirectoryName(project)!, "bin", configuration, framework, name + ".dll");
            Assert.True(File.Exists(assembly), $"{assembly} is not built. Run `dotnet test --solution Northgate.slnx`.");
            methods.AddRange(ReadTestMethods(assembly));
        }
        // This check is not part of the R01 baseline it guards.
        return [.. methods
            .Where(m => !m.Name.StartsWith(nameof(BaselineTestsPresentTests) + ".", StringComparison.Ordinal))
            .DistinctBy(m => m.Name)
            .OrderBy(m => m.Name, StringComparer.Ordinal)];
    }

    private static List<TestMethod> ReadTestMethods(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var found = new List<TestMethod>();
        foreach (var typeHandle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(typeHandle);
            foreach (var methodHandle in type.GetMethods())
            {
                var method = metadata.GetMethodDefinition(methodHandle);
                if (method.GetCustomAttributes().Any(a => IsTestAttribute(metadata, metadata.GetCustomAttribute(a))))
                {
                    var name = TypeName(metadata, type);
                    var outermost = type;
                    while (!outermost.GetDeclaringType().IsNil) { outermost = metadata.GetTypeDefinition(outermost.GetDeclaringType()); }
                    var ns = metadata.GetString(outermost.Namespace);
                    found.Add(new TestMethod(
                        name + "." + metadata.GetString(method.Name),
                        assemblyPath,
                        ns.Length == 0 ? name : ns + "." + name,
                        metadata.GetString(method.Name)));
                }
            }
        }
        return found;
    }

    private static bool IsTestAttribute(MetadataReader metadata, CustomAttribute attribute)
    {
        if (attribute.Constructor.Kind != HandleKind.MemberReference) { return false; }
        var constructor = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
        if (constructor.Parent.Kind != HandleKind.TypeReference) { return false; }
        var type = metadata.GetTypeReference((TypeReferenceHandle)constructor.Parent);
        var name = metadata.GetString(type.Name);
        return metadata.GetString(type.Namespace) == "Xunit"
            && (name == "FactAttribute" || name == "TheoryAttribute");
    }

    private static string TypeName(MetadataReader metadata, TypeDefinition type)
    {
        var name = metadata.GetString(type.Name);
        var declaring = type.GetDeclaringType();
        return declaring.IsNil ? name : TypeName(metadata, metadata.GetTypeDefinition(declaring)) + "+" + name;
    }
}
