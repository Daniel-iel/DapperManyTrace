using System.Data.Common;
using DapperMany.Trace.Sample.Configuration;
using Dapper;
using Microsoft.Data.Sqlite;

namespace DapperMany.Trace.Sample.Database.Providers;

/// <summary>Provides SQLite setup and sample-query behavior.</summary>
public sealed class SqliteDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    /// <summary>Initializes the SQLite provider.</summary>
    /// <param name="connectionStrings">The configured connection strings.</param>
    public SqliteDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.Sqlite;
    }

    /// <inheritdoc/>
    public DatabaseProviderKind Kind => DatabaseProviderKind.Sqlite;
    /// <inheritdoc/>
    public string SlowQuerySql => """
        WITH RECURSIVE cnt(x) AS (
            SELECT 1
            UNION ALL
            SELECT x + 1 FROM cnt WHERE x < 5000000
        )
        SELECT sum(x) FROM cnt
        """;

    /// <inheritdoc/>
    public DbConnection CreateConnection()
    {
        return new SqliteConnection(_connectionString);
    }

    /// <inheritdoc/>
    public async Task InitializeAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(
            new CommandDefinition(
                "CREATE TABLE Customers (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL)",
                cancellationToken: cancellationToken));
        await connection.ExecuteAsync(
            new CommandDefinition(
                "INSERT INTO Customers (Id, Name) VALUES (@Id, @Name)",
                new { Id = 1, Name = "Ada" },
                cancellationToken: cancellationToken));
    }
}
