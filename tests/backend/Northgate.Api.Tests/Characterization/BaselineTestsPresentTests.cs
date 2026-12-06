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
/// before running any, so the assemblies read here are current.
/// </summary>
public sealed class BaselineTestsPresentTests
{
    private const string FileName = "r01-baseline-tests.json";

    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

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
        var current = CurrentTestMethods();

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
    }

    private static List<string> CurrentTestMethods()
    {
        var outputDir = new DirectoryInfo(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory));
        var framework = outputDir.Name;
        var configuration = outputDir.Parent!.Name;
        var testsRoot = Path.Combine(GoldenFiles.RepoRoot, "tests", "backend");

        var methods = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var project in Directory.EnumerateFiles(testsRoot, "*.csproj", SearchOption.AllDirectories))
        {
            var name = Path.GetFileNameWithoutExtension(project);
            var assembly = Path.Combine(Path.GetDirectoryName(project)!, "bin", configuration, framework, name + ".dll");
            Assert.True(File.Exists(assembly), $"{assembly} is not built. Run `dotnet test --solution Northgate.slnx`.");
            methods.UnionWith(ReadTestMethods(assembly));
        }
        // This check is not part of the R01 baseline it guards.
        methods.RemoveWhere(m => m.StartsWith(nameof(BaselineTestsPresentTests) + ".", StringComparison.Ordinal));
        return [.. methods];
    }

    private static List<string> ReadTestMethods(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var found = new List<string>();
        foreach (var typeHandle in metadata.TypeDefinitions)
        {
            var type = metadata.GetTypeDefinition(typeHandle);
            foreach (var methodHandle in type.GetMethods())
            {
                var method = metadata.GetMethodDefinition(methodHandle);
                if (method.GetCustomAttributes().Any(a => IsTestAttribute(metadata, metadata.GetCustomAttribute(a))))
                {
                    found.Add(TypeName(metadata, type) + "." + metadata.GetString(method.Name));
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
