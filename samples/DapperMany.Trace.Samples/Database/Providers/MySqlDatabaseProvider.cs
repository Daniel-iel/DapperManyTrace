using System.Data.Common;
using DapperMany.Trace.Sample.Configuration;
using Dapper;
using MySqlConnector;

namespace DapperMany.Trace.Sample.Database.Providers;

/// <summary>Provides MySQL setup and sample-query behavior.</summary>
public sealed class MySqlDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    /// <summary>Initializes the MySQL provider.</summary>
    /// <param name="connectionStrings">The configured connection strings.</param>
    public MySqlDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.MySql;
    }

    /// <inheritdoc/>
    public DatabaseProviderKind Kind => DatabaseProviderKind.MySql;
    /// <inheritdoc/>
    public string SlowQuerySql => """
        WITH RECURSIVE cnt(x) AS (
            SELECT 1
            UNION ALL
            SELECT x + 1 FROM cnt WHERE x < 5000000
        )
        SELECT SUM(x) FROM cnt
        """;

    /// <inheritdoc/>
    public DbConnection CreateConnection()
    {
        return new MySqlConnection(_connectionString);
    }

    /// <inheritdoc/>
    public async Task InitializeAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(
            new CommandDefinition(
                "SET SESSION cte_max_recursion_depth = 10000000",
                cancellationToken: cancellationToken));
    }
}
