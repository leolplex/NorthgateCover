using System.Text.RegularExpressions;

namespace Northgate.ArchitectureTests.Guidance;

/// <summary>
/// 009:FR-005: the README states how NFR1 is met and which tests prove it, and every test it
/// names exists.
/// </summary>
public sealed partial class TraceabilityReadmeTests
{
    [Fact]
    [Trait("Spec", "009:FR-005")]
    public void The_README_says_how_NFR1_is_met_and_names_tests_that_exist()
    {
        var readme = File.ReadAllText(RepoFiles.Path("README.md"));
        var start = readme.IndexOf("NFR1 (feature 009)", StringComparison.Ordinal);
        Assert.True(start >= 0, "README has no NFR1 (feature 009) section");
        var end = readme.IndexOf("Cut, and why:", start, StringComparison.Ordinal);
        var section = readme[start..(end < 0 ? readme.Length : end)];

        Assert.Contains("recordedOn", section, StringComparison.Ordinal);
        Assert.Contains("BEFORE UPDATE", section, StringComparison.Ordinal);
        Assert.Contains("CANCELLATION_REASON_REQUIRED", section, StringComparison.Ordinal);

        var named = TestClassName().Matches(section).Select(match => match.Groups["name"].Value).Distinct().ToList();
        var files = Directory.GetFiles(RepoFiles.Path("tests/backend"), "*Tests.cs", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(["TraceabilityTests", "PremiumMovementImmutabilityTests"], named);
        Assert.All(named, name => Assert.Contains(name, files));
    }

    [GeneratedRegex("`(?<name>\\w+Tests)`")]
    private static partial Regex TestClassName();
}
