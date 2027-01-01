using System.Data.Common;
using DapperMany.Trace.Sample.Configuration;
using Dapper;
using MySqlConnector;

namespace DapperMany.Trace.Sample.Database.Providers;

public sealed class MySqlDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    public MySqlDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.MySql;
    }

    public DatabaseProviderKind Kind => DatabaseProviderKind.MySql;

    public string SlowQuerySql => """
        WITH RECURSIVE cnt(x) AS (
            SELECT 1
            UNION ALL
            SELECT x + 1 FROM cnt WHERE x < 5000000
        )
        SELECT SUM(x) FROM cnt
        """;

    public DbConnection CreateConnection()
    {
        return new MySqlConnection(_connectionString);
    }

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
