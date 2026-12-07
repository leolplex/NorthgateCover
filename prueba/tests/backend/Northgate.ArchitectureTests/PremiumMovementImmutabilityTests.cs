using System.Reflection;
using System.Text.RegularExpressions;
using Northgate.Policy.Application;
using Northgate.Policy.Domain;
using Northgate.Policy.Infrastructure.Persistence;

namespace Northgate.ArchitectureTests;

/// <summary>
/// 009:US3-AS2: the code offers no way to change or remove a saved premium movement. The
/// triggers refuse it in the store (TraceabilityTests); this shows nothing in the code tries.
/// </summary>
public sealed partial class PremiumMovementImmutabilityTests
{
    private static readonly string[] ChangingVerbs = ["Update", "Remove", "Delete"];

    [Fact]
    [Trait("Spec", "009:US3-AS2")]
    [Trait("Spec", "009:FR-003")]
    public void A_premium_movement_has_no_public_setter_or_method()
    {
        var type = typeof(PremiumMovement);

        var settable = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.SetMethod is { IsPublic: true })
            .Select(p => p.Name);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName)
            .Select(m => m.Name);

        Assert.Empty(settable);
        Assert.Empty(methods);
    }

    [Theory]
    [Trait("Spec", "009:US3-AS2")]
    [Trait("Spec", "009:FR-003")]
    [InlineData(typeof(IPolicyStore))]
    [InlineData(typeof(PolicyStore))]
    [InlineData(typeof(Policy.Domain.Policy))]
    public void Nothing_offers_to_update_remove_or_delete(Type type)
    {
        var changing = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Select(m => m.Name)
            .Where(name => ChangingVerbs.Any(verb => name.StartsWith(verb, StringComparison.Ordinal)));

        Assert.Empty(changing);
    }

    /// <summary>
    /// The paths names alone would miss: an EF call that removes, updates or attaches, a bulk
    /// ExecuteUpdate/ExecuteDelete, an entity state set to Modified or Deleted, or raw SQL
    /// changing PremiumMovements. Migrations are excluded; they create the triggers.
    /// </summary>
    [Fact]
    [Trait("Spec", "009:US3-AS2")]
    [Trait("Spec", "009:FR-003")]
    public void The_Policy_module_source_has_no_call_that_changes_or_removes_rows()
    {
        var offending = Directory.GetFiles(RepoFiles.Path("src/backend/Modules/Policy"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsGeneratedOrMigration(path))
            .SelectMany(path => File.ReadLines(path).Select((line, i) => (path, line, number: i + 1)))
            .Where(x => ChangingCall().IsMatch(x.line))
            .Select(x => $"{Path.GetRelativePath(RepoFiles.Root, x.path)}:{x.number}: {x.line.Trim()}");

        Assert.Empty(offending);
    }

    /// <summary>The scan finds each kind of call it is meant to catch.</summary>
    [Theory]
    [Trait("Spec", "009:US3-AS2")]
    [InlineData("db.PremiumMovements.Remove(movement);")]
    [InlineData("db.Update(policy);")]
    [InlineData("await db.PremiumMovements.ExecuteDeleteAsync(token);")]
    [InlineData("entry.State = EntityState.Modified;")]
    [InlineData("db.Database.ExecuteSqlRaw(\"DELETE FROM PremiumMovements\");")]
    public void The_scan_catches_a_changing_call(string line) => Assert.Matches(ChangingCall(), line);

    private static bool IsGeneratedOrMigration(string path)
    {
        var parts = path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return parts.Contains("Migrations") || parts.Contains("obj") || parts.Contains("bin");
    }

    [GeneratedRegex(@"\.(Remove|RemoveRange|Update|UpdateRange|Attach)\(|Execute(Update|Delete)(Async)?\(|EntityState\.(Modified|Deleted)|\b(UPDATE|DELETE\s+FROM)\s+""?PremiumMovements")]
    private static partial Regex ChangingCall();
}
