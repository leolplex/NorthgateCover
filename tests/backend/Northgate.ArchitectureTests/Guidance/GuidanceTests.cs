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
    /// <summary>Also catches Northgate.Domain.Tests; a module's Northgate.Quoting.Domain never matches.</summary>
    private const string RemovedProject = "Northgate.Domain";

    [Fact]
    [Trait("Spec", "002:FR-013")]
    [Trait("Spec", "002:US4-AS1")]
    public void No_guidance_file_names_the_removed_Northgate_Domain_project()
    {
        var mentions = GuidanceFiles()
            .SelectMany(file => File.ReadLines(file)
                .Select((line, index) => (Line: line, Number: index + 1))
                .Where(line => line.Line.Contains(RemovedProject, StringComparison.Ordinal))
                .Select(line => $"{Path.GetRelativePath(RepoFiles.Root, file)}:{line.Number}: {line.Line.Trim()}"));

        Assert.Empty(mentions);
    }

    [Theory]
    [InlineData("docs/architecture/c4-components-api.md")]
    [InlineData("docs/architecture/c4-dynamic-create-quote.md")]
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

    /// <summary>CLAUDE.md, README.md, scripts/*.ps1, .github/workflows/*.yml, docs/architecture/c4-*.md.</summary>
    private static IEnumerable<string> GuidanceFiles() =>
        new[] { RepoFiles.Path("CLAUDE.md"), RepoFiles.Path("README.md") }
            .Concat(Directory.EnumerateFiles(RepoFiles.Path("scripts"), "*.ps1"))
            .Concat(Directory.EnumerateFiles(RepoFiles.Path(".github/workflows"), "*.yml"))
            .Concat(Directory.EnumerateFiles(RepoFiles.Path("docs/architecture"), "c4-*.md"));

    [GeneratedRegex(@"<b>(?<name>[^<]+)</b>")]
    private static partial Regex BoldName();

    [GeneratedRegex(@"^\s*participant\s+\w+\s+as\s+(?<name>[^\r\n<]+)", RegexOptions.Multiline)]
    private static partial Regex Participant();

    /// <summary>PascalCase words, optionally an I prefix: QuotingDbContext, IQuotingModule; not SQLite or "Quote store".</summary>
    [GeneratedRegex(@"^I?(?:[A-Z][a-z0-9]+)+$")]
    private static partial Regex TypeLikeName();
}
