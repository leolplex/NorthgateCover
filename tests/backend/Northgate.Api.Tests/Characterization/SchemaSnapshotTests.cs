using Microsoft.Data.Sqlite;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// Quoting's schema in a fresh database is R01's, byte for byte (002 FR-006): the Quotes table,
/// the Quotes_NoUpdate trigger and the migration history and lock tables, read from
/// sqlite_master with plain SQL so the check does not depend on the DbContext's name or
/// location. From 003 on, the Policy module adds its own tables next to them; the snapshot
/// covers only R01's objects, and the Policy objects and later Quoting tables (008) are listed
/// by name.
/// </summary>
public sealed class SchemaSnapshotTests
{
    private const string FileName = "r01-quotes-schema.sql";

    [Fact]
    [Trait("Spec", "002:FR-006")]
    [Trait("Spec", "002:US2-AS3")]
    public void A_new_database_gets_the_R01_schema()
    {
        using var factory = new NorthgateApiFactory();
        _ = factory.Services; // starts the host, which applies the migrations

        var actual = Snapshot(factory.Connection);

        if (GoldenFiles.IsWriting) { GoldenFiles.WriteAndFail(FileName, actual); }
        Assert.Equal(GoldenFiles.Read(FileName), actual);
    }

    [Fact]
    [Trait("Spec", "002:FR-006")]
    public void A_new_database_also_gets_the_Policy_tables_and_their_own_history()
    {
        using var factory = new NorthgateApiFactory();
        _ = factory.Services;

        using var command = factory.Connection.CreateCommand();
        command.CommandText = $"SELECT name FROM sqlite_master WHERE type = 'table' AND tbl_name NOT IN ({R01Tables}) AND name NOT LIKE 'sqlite_%' ORDER BY name";
        using var reader = command.ExecuteReader();
        var tables = new List<string>();
        while (reader.Read()) { tables.Add(reader.GetString(0)); }

        Assert.Equal(["Policies", "PolicyVersions", "PremiumMovements", "QuoteReviewRequirements", "QuoteReviews", "__EFMigrationsHistory_Policy"], tables);
    }

    // The tables R01 created; their objects are the snapshot.
    private const string R01Tables = "'Quotes', '__EFMigrationsHistory', '__EFMigrationsLock'";

    /// <summary>
    /// Every schema object on R01's tables, as "-- type name on table" and its SQL, objects
    /// separated by a blank line and the text ending in one newline.
    /// </summary>
    public static string Snapshot(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            $"SELECT type, name, tbl_name, sql FROM sqlite_master WHERE name NOT LIKE 'sqlite_%' AND tbl_name IN ({R01Tables}) ORDER BY name";
        using var reader = command.ExecuteReader();
        var objects = new List<string>();
        while (reader.Read())
        {
            var sql = reader.IsDBNull(3) ? "" : reader.GetString(3).ReplaceLineEndings("\n");
            objects.Add($"-- {reader.GetString(0)} {reader.GetString(1)} on {reader.GetString(2)}\n{sql};\n");
        }
        return string.Join("\n", objects);
    }
}
