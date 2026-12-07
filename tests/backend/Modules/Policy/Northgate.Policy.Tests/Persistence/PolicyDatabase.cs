using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Northgate.Policy.Infrastructure.Persistence;

namespace Northgate.Policy.Tests.Persistence;

/// <summary>
/// A private in-memory SQLite database with Policy's migrations applied, plus plain-SQL helpers
/// so assertions do not go through the code under test.
/// </summary>
public sealed class PolicyDatabase : IDisposable
{
    private PolicyDatabase(SqliteConnection connection)
    {
        Connection = connection;
    }

    public SqliteConnection Connection { get; }

    /// <summary>An empty database with Policy's migrations applied.</summary>
    public static PolicyDatabase Migrated()
    {
        var database = Empty();
        using var context = database.NewContext();
        context.Database.Migrate();
        return database;
    }

    /// <summary>An empty database, nothing applied.</summary>
    public static PolicyDatabase Empty()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        return new PolicyDatabase(connection);
    }

    public PolicyDbContext NewContext() =>
        new(new DbContextOptionsBuilder<PolicyDbContext>().UseSqlite(Connection).Options);

    public void Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public long Count(string table) => Convert.ToInt64(Scalar($"SELECT COUNT(*) FROM \"{table}\""), CultureInfo.InvariantCulture);

    public object? Scalar(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    /// <summary>Each row as its values joined by "|", rows joined by newlines.</summary>
    public string Rows(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new StringBuilder();
        while (reader.Read())
        {
            var values = Enumerable.Range(0, reader.FieldCount).Select(i => Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture));
            rows.Append(string.Join('|', values)).Append('\n');
        }
        return rows.ToString().TrimEnd('\n');
    }

    public void Dispose() => Connection.Dispose();
}
