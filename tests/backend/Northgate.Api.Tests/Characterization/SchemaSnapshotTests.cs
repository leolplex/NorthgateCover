using Microsoft.Data.Sqlite;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// The schema a fresh database gets is R01's, byte for byte (002 FR-006): the Quotes table,
/// the Quotes_NoUpdate trigger and the migration history table, read from sqlite_master with
/// plain SQL so the check does not depend on the DbContext's name or location.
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

    /// <summary>
    /// Every schema object except SQLite's own, as "-- type name on table" and its SQL, objects
    /// separated by a blank line and the text ending in one newline.
    /// </summary>
    public static string Snapshot(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT type, name, tbl_name, sql FROM sqlite_master WHERE name NOT LIKE 'sqlite_%' ORDER BY name";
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
