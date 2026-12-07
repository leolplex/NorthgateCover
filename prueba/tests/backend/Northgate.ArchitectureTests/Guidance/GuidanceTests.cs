using System.Text.RegularExpressions;
using Northgate.ArchitectureTests.Rules;

namespace Northgate.ArchitectureTests.Guidance;

/// <summary>
/// The project's guidance matches the code (002 US4): conventions, README, scripts, CI and the
/// as-built diagrams no longer name the removed Northgate.Domain project, and every component or
/// participant the as-built diagrams name as a type exists in the production assemblies.
/// </summary>
public sealed partial class GuidanceTests
{
    /// <summary>
    /// Names 002 removed: the R01 domain project (which also catches Northgate.Domain.Tests; a
    /// module's Northgate.Quoting.Domain never matches), and the host's old persistence.
    /// </summary>
    private static readonly string[] _removedNames = ["Northgate.Domain", "NorthgateDbContext", "Northgate.Api.Persistence"];

    /// <summary>Subgraphs of the as-built components diagram and the assemblies their components live in.</summary>
    private static readonly Dictionary<string, string> _subgraphAssemblyPrefix = new(StringComparer.Ordinal)
    {
        ["host"] = "Northgate.Api",
        ["quoting"] = "Northgate.Quoting.",
        ["policy"] = "Northgate.Policy.",
        ["blocks"] = "Northgate.BuildingBlocks",
    };

    [Fact]
    [Trait("Spec", "002:FR-013")]
    [Trait("Spec", "002:US4-AS1")]
    public void No_guidance_file_names_what_002_removed()
    {
        var mentions = GuidanceFiles()
            .SelectMany(file => File.ReadLines(file)
                .Select((line, index) => (Line: line, Number: index + 1))
                .Where(line => _removedNames.Any(name => line.Line.Contains(name, StringComparison.Ordinal)))
                .Select(line => $"{Path.GetRelativePath(RepoFiles.Root, file)}:{line.Number}: {line.Line.Trim()}"));

        Assert.Empty(mentions);
    }

    [Theory]
    [InlineData("docs/architecture/c4-components-api.md")]
    [InlineData("docs/architecture/c4-dynamic-create-quote.md")]
    [InlineData("docs/architecture/c4-dynamic-issue-policy.md")]
    [Trait("Spec", "002:US4-AS2")]
    public void Every_type_an_as_built_diagram_names_exists_in_production(string diagram)
    {
        var text = File.ReadAllText(RepoFiles.Path(diagram));
        var named = BoldName().Matches(text).Concat(Participant().Matches(text))
            .Select(match => match.Groups["name"].Value.Trim())
            .Where(name => TypeLikeName().IsMatch(name))
            .Distinct()
            .ToList();
        var types = ArchitectureScope.Production.Types.Select(type => type.Name).ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(named);
        var missing = named.Where(name => !types.Contains(name)).ToList();

        Assert.Empty(missing);
    }

    [Fact]
    [Trait("Spec", "002:FR-013")]
    [Trait("Spec", "002:US4-AS2")]
    public void Every_component_of_the_as_built_diagram_lives_where_the_diagram_places_it()
    {
        var types = ArchitectureScope.Production.Types
            .GroupBy(type => type.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Select(type => type.Assembly.GetName().Name!).ToList(), StringComparer.Ordinal);
        var misplaced = new List<string>();
        var checkedCount = 0;
        string? subgraph = null;
        foreach (var line in File.ReadLines(RepoFiles.Path("docs/architecture/c4-components-api.md")))
        {
            var opening = Subgraph().Match(line);
            if (opening.Success) { subgraph = opening.Groups["id"].Value; continue; }
            if (line.Trim() == "end") { subgraph = null; continue; }

            var component = Component().Match(line);
            if (!component.Success || subgraph is null || !_subgraphAssemblyPrefix.TryGetValue(subgraph, out var prefix)) { continue; }
            var name = component.Groups["name"].Value;
            var part = component.Groups["part"];
            var expected = part.Success ? "Northgate." + part.Value : null;
            var assemblies = types.GetValueOrDefault(name) ?? [];
            checkedCount++;
            if (!assemblies.Any(assembly => expected is null ? assembly.StartsWith(prefix, StringComparison.Ordinal) : assembly == expected))
            {
                misplaced.Add($"{name}: drawn in {subgraph}{(expected is null ? "" : $" as {part.Value}")}, found in [{string.Join(", ", assemblies)}]");
            }
        }

        Assert.True(checkedCount >= 16, $"Only {checkedCount} components were read from the diagram.");
        Assert.Empty(misplaced);
    }

    /// <summary>CLAUDE.md, README.md, scripts/*.ps1, .github/workflows/*.yml, docs/architecture/c4-*.md.</summary>
    private static IEnumerable<string> GuidanceFiles() =>
        new[] { RepoFiles.Path("CLAUDE.md"), RepoFiles.Path("README.md") }
            .Concat(Directory.EnumerateFiles(RepoFiles.Path("scripts"), "*.ps1"))
            .Concat(Directory.EnumerateFiles(RepoFiles.Path("../.github/workflows"), "*.yml"))
            .Concat(Directory.EnumerateFiles(RepoFiles.Path("docs/architecture"), "c4-*.md"));

    [GeneratedRegex(@"^\s*subgraph\s+(?<id>\w+)\[")]
    private static partial Regex Subgraph();

    /// <summary>A node whose bold name is a type, with an optional "[Quoting.Part" label after it.</summary>
    [GeneratedRegex(@"<b>(?<name>I?(?:[A-Z][a-z0-9]+)+)</b>(?:<br/><i>\[(?<part>[A-Z]\w*\.[A-Z]\w*)(?=[,\]]))?")]
    private static partial Regex Component();

    [GeneratedRegex(@"<b>(?<name>[^<]+)</b>")]
    private static partial Regex BoldName();

    [GeneratedRegex(@"^\s*participant\s+\w+\s+as\s+(?<name>[^\r\n<]+)", RegexOptions.Multiline)]
    private static partial Regex Participant();

    /// <summary>PascalCase words, optionally an I prefix: QuotingDbContext, IQuotingModule; not SQLite or "Quote store".</summary>
    [GeneratedRegex(@"^I?(?:[A-Z][a-z0-9]+)+$")]
    private static partial Regex TypeLikeName();
}
