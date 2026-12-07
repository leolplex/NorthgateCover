using Microsoft.EntityFrameworkCore;

namespace Northgate.Policy.Tests.Persistence;

/// <summary>
/// Policy's tables come from its own migration history, sit next to R01's quotes without
/// touching them (003 research P-05, EC-007).
/// </summary>
public sealed class PolicyMigrationTests
{
    // Quotes RC-01 and RC-02 as the R01 host stored them (see Api.Tests UpgradeFromR01Tests).
    private const string R01Data = """
        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ('20261205212006_InitialQuotes', '10.0.15');
        INSERT INTO "Quotes" VALUES (1, 'Corner Books', 'RETAIL_SHOP', 20000000, '2027-01-15', '2028-01-14', 42000, 0, 0, 42000, '2026-12-05 10:00:00+01:00', '2026-12-05', '2027-01-04');
        INSERT INTO "Quotes" VALUES (2, 'Corner Books', 'RESTAURANT', 60000000, '2027-01-15', '2028-01-14', 204000, 20400, 0, 224400, '2026-12-05 10:00:00+01:00', '2026-12-05', '2027-01-04');
        """;

    private static string R01Schema() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "scenarios", "r01-quotes-schema.sql"));

    [Fact]
    [Trait("Spec", "003:EC-007")]
    public void A_database_written_by_R01_gains_the_policy_tables_with_its_quotes_untouched()
    {
        using var database = PolicyDatabase.Empty();
        database.Execute(R01Schema());
        database.Execute(R01Data);
        var quotes = database.Rows("SELECT * FROM Quotes ORDER BY Id");
        var quotingHistory = database.Rows("SELECT * FROM __EFMigrationsHistory");

        using (var context = database.NewContext())
        {
            context.Database.Migrate();
        }

        Assert.Equal(quotes, database.Rows("SELECT * FROM Quotes ORDER BY Id"));
        Assert.Equal(quotingHistory, database.Rows("SELECT * FROM __EFMigrationsHistory"));
        Assert.Equal(
            "Policies\nPolicyVersions\nPremiumMovements",
            database.Rows("SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('Policies', 'PolicyVersions', 'PremiumMovements') ORDER BY name"));
    }

    [Fact]
    [Trait("Spec", "003:EC-007")]
    public void Policy_migrations_are_recorded_in_their_own_history_table()
    {
        using var database = PolicyDatabase.Migrated();

        Assert.Equal(2L, database.Count("__EFMigrationsHistory_Policy"));
        Assert.EndsWith("_InitialPolicies", (string?)database.Scalar("SELECT MigrationId FROM __EFMigrationsHistory_Policy ORDER BY MigrationId LIMIT 1"), StringComparison.Ordinal);
        Assert.Null(database.Scalar("SELECT name FROM sqlite_master WHERE name = '__EFMigrationsHistory'"));
    }
}
