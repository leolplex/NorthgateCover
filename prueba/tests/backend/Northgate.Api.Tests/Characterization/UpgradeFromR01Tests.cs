using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Northgate.Api.Tests.Infrastructure;

namespace Northgate.Api.Tests.Characterization;

/// <summary>
/// A database written by R01 keeps working (002 FR-005, EC-003). The database is built as R01
/// left it: the recorded schema, R01's history row, and three quotes (RC-01..RC-03) exactly as
/// the R01 host stored them. Everything is read and compared with plain SQL, so the test does
/// not depend on the DbContext's name or location.
/// </summary>
public sealed class UpgradeFromR01Tests
{
    // Rows as the R01 host wrote them for RC-01..RC-03 on 2026-12-05T10:00 Europe/Madrid.
    private const string R01Data = """
        INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ('20261205212006_InitialQuotes', '10.0.15');
        INSERT INTO "Quotes" VALUES (1, 'Corner Books', 'RETAIL_SHOP', 20000000, '2027-01-15', '2028-01-14', 42000, 0, 0, 42000, '2026-12-05 10:00:00+01:00', '2026-12-05', '2027-01-04');
        INSERT INTO "Quotes" VALUES (2, 'Corner Books', 'RESTAURANT', 60000000, '2027-01-15', '2028-01-14', 204000, 20400, 0, 224400, '2026-12-05 10:00:00+01:00', '2026-12-05', '2027-01-04');
        INSERT INTO "Quotes" VALUES (3, 'Corner Books', 'OFFICE', 10000000, '2027-01-15', '2028-01-14', 12000, 0, 3000, 15000, '2026-12-05 10:00:00+01:00', '2026-12-05', '2027-01-04');
        """;

    [Fact]
    [Trait("Spec", "002:FR-005")]
    [Trait("Spec", "002:US2-AS1")]
    [Trait("Spec", "002:US2-AS2")]
    [Trait("Spec", "002:US2-AS4")]
    [Trait("Spec", "002:EC-003")]
    [Trait("Spec", "002:SC-003")]
    public async Task A_database_written_by_R01_is_served_unchanged_and_keeps_counting()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        Execute(connection, GoldenFiles.Read("r01-quotes-schema.sql"));
        Execute(connection, R01Data);
        var r01Quotes = Rows(connection, "SELECT * FROM Quotes ORDER BY Id");

        using var factory = NorthgateApiFactory.OnExistingDatabase(connection);
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            new Uri("/api/quotes", UriKind.Relative),
            new { businessName = "Corner Books", businessType = "RETAIL_SHOP", insuredValue = 200_000.00m, startDate = "2026-12-05" },
            TestContext.Current.CancellationToken);

        // US2-AS1: the host started on the R01 database and left R01's objects as they were;
        // it added only the later Quoting tables (008: QuoteReviewRequirements, QuoteReviews).
        Assert.Equal(GoldenFiles.Read("r01-quotes-schema.sql"), SchemaSnapshotTests.Snapshot(connection));
        Assert.Equal(
            "20261205212006_InitialQuotes|10.0.15\n20261207123227_QuoteReviewRequirements|10.0.15\n20261207124517_QuoteReviews|10.0.15",
            Rows(connection, "SELECT * FROM __EFMigrationsHistory ORDER BY MigrationId"));

        // US2-AS2: the reference sequence continues after R01's quotes.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var quote = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("Q-000004", quote.GetProperty("reference").GetString());

        // US2-AS1: every R01 quote keeps every value.
        Assert.Equal(r01Quotes, Rows(connection, "SELECT * FROM Quotes WHERE Id <= 3 ORDER BY Id"));

        // US2-AS4: R01 quotes stay immutable.
        var update = Assert.Throws<SqliteException>(() => Execute(connection, "UPDATE Quotes SET BusinessName = 'Changed' WHERE Id = 1"));
        Assert.Contains("Quotes are immutable", update.Message, StringComparison.Ordinal);
    }

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    /// <summary>Each row as its values joined by "|", rows joined by newlines.</summary>
    private static string Rows(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new StringBuilder();
        while (reader.Read())
        {
            var values = Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture));
            rows.Append(string.Join('|', values)).Append('\n');
        }
        return rows.ToString().TrimEnd('\n');
    }
}
