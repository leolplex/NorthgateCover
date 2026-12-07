using System.Text.RegularExpressions;

namespace Northgate.ArchitectureTests.Guidance;

/// <summary>
/// 010:FR-007: the README states how NFR2 is met (the format, the catalogues, how pages show
/// errors) and which tests prove it, and every test it names exists.
/// </summary>
public sealed partial class ErrorsReadmeTests
{
    private static readonly HashSet<string> ProvingTests = new(StringComparer.Ordinal)
    {
        "ErrorContractSweepTests", "ErrorFormatTests", "ErrorCatalogTests",
    };

    [Fact]
    [Trait("Spec", "010:FR-007")]
    [Trait("Spec", "010:US3-AS1")]
    public void FR007_the_README_explains_NFR2()
    {
        var readme = File.ReadAllText(RepoFiles.Path("README.md"));
        var start = readme.IndexOf("NFR2 (feature 010)", StringComparison.Ordinal);
        Assert.True(start >= 0, "README has no NFR2 (feature 010) section");
        var end = readme.IndexOf("Cut, and why:", start, StringComparison.Ordinal);
        var section = readme[start..(end < 0 ? readme.Length : end)];

        Assert.Contains("application/problem+json", section, StringComparison.Ordinal);
        Assert.Contains("error-codes.md", section, StringComparison.Ordinal);
        Assert.Contains("above the form", section, StringComparison.Ordinal);

        var named = TestClassName().Matches(section).Select(match => match.Groups["name"].Value).Distinct().ToList();
        var classes = Directory.GetFiles(RepoFiles.Path("tests/backend"), "*Tests.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .ToHashSet(StringComparer.Ordinal);
        // The README may name more proof, in any order; these three must be there (010 review F5).
        Assert.Subset(named.ToHashSet(StringComparer.Ordinal), ProvingTests);
        Assert.All(named, name => Assert.Contains(name, classes));

        Assert.Contains("`problem-details.spec.ts`", section, StringComparison.Ordinal);
        Assert.True(File.Exists(RepoFiles.Path("src/frontend/src/app/core/api/problem-details.spec.ts")));
    }

    [GeneratedRegex("`(?<name>\\w+Tests)`")]
    private static partial Regex TestClassName();
}
