namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// Golden files recorded once on R01 code (002 research M-08). Normal runs only compare.
/// Setting NORTHGATE_WRITE_GOLDEN=1 rewrites the file in tests/scenarios and fails the test, so
/// a rewrite can never pass by accident; unset it and run again.
/// </summary>
public static class GoldenFiles
{
    public static bool IsWriting =>
        Environment.GetEnvironmentVariable("NORTHGATE_WRITE_GOLDEN") == "1";

    public static string RepoRoot { get; } = FindRepoRoot();

    /// <summary>The source copy under tests/scenarios, not the one next to the assembly.</summary>
    public static string ScenarioPath(string fileName) =>
        Path.Combine(RepoRoot, "tests", "scenarios", fileName);

    /// <summary>Writes the file and fails, telling the caller to unset the variable.</summary>
    public static void WriteAndFail(string fileName, string content)
    {
        File.WriteAllText(ScenarioPath(fileName), content.ReplaceLineEndings("\n"));
        Assert.Fail($"Golden file {fileName} written. Unset NORTHGATE_WRITE_GOLDEN and run again.");
    }

    public static string Read(string fileName)
    {
        var path = ScenarioPath(fileName);
        Assert.True(File.Exists(path), $"Golden file {path} is missing. Record it on R01 with NORTHGATE_WRITE_GOLDEN=1.");
        return File.ReadAllText(path).ReplaceLineEndings("\n");
    }

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Northgate.slnx"))) { return dir.FullName; }
        }
        throw new InvalidOperationException($"Northgate.slnx not found above {AppContext.BaseDirectory}.");
    }
}
