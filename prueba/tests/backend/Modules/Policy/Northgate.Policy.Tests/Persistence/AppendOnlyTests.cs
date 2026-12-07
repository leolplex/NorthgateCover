using Microsoft.Data.Sqlite;
using Northgate.Policy.Infrastructure.Persistence;
using Northgate.Policy.Tests.Domain;
using PolicyEntity = Northgate.Policy.Domain.Policy;

namespace Northgate.Policy.Tests.Persistence;

/// <summary>
/// Policies, versions and premium movements are append-only in the database itself, even for
/// writes that bypass the application (003 FR-012, constitution Principle IV).
/// </summary>
public sealed class AppendOnlyTests : IDisposable
{
    private readonly PolicyDatabase _database = PolicyDatabase.Migrated();

    public void Dispose() => _database.Dispose();

    public static TheoryData<string, string> Writes => new()
    {
        { "Policies", "UPDATE Policies SET BusinessName = 'Changed'" },
        { "Policies", "DELETE FROM Policies" },
        { "PolicyVersions", "UPDATE PolicyVersions SET AnnualPremium = 0" },
        { "PolicyVersions", "DELETE FROM PolicyVersions" },
        { "PremiumMovements", "UPDATE PremiumMovements SET Amount = 0" },
        { "PremiumMovements", "DELETE FROM PremiumMovements" },
    };

    [Theory]
    [MemberData(nameof(Writes))]
    [Trait("Spec", "003:FR-012")]
    [Trait("Spec", "003:SC-003")]
    public async Task Updating_or_deleting_a_saved_row_fails(string table, string sql)
    {
        var @case = IssueCases.Get("IC-01");
        var policy = Assert.IsType<PolicyEntity>(PolicyEntity.Issue(@case.Quote, "Ana", @case.Now, IssueCases.Calendar).Policy);
        await using (var context = _database.NewContext())
        {
            await new PolicyStore(context).AddAsync(policy, TestContext.Current.CancellationToken);
        }
        var before = _database.Rows($"SELECT * FROM {table}");

        var error = Assert.Throws<SqliteException>(() => _database.Execute(sql));

        Assert.Contains($"{table} are append-only", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, _database.Rows($"SELECT * FROM {table}"));
    }
}
