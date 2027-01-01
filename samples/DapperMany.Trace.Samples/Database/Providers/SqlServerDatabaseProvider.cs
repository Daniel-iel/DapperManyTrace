using System.Data.Common;
using DapperMany.Trace.Sample.Configuration;
using Microsoft.Data.SqlClient;

namespace DapperMany.Trace.Sample.Database.Providers;

/// <summary>Provides SQL Server setup and sample-query behavior.</summary>
public sealed class SqlServerDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    /// <summary>Initializes the SQL Server provider.</summary>
    /// <param name="connectionStrings">The configured connection strings.</param>
    public SqlServerDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.SqlServer;
    }

    /// <inheritdoc/>
    public DatabaseProviderKind Kind => DatabaseProviderKind.SqlServer;
    /// <inheritdoc/>
    public string SlowQuerySql => """
        WITH N AS (
            SELECT CAST(1 AS BIGINT) AS x
            UNION ALL
            SELECT x + 1 FROM N WHERE x < 5000000
        )
        SELECT SUM(x) FROM N
        OPTION (MAXRECURSION 0)
        """;

    /// <inheritdoc/>
    public DbConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }

    /// <inheritdoc/>
    public Task InitializeAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
