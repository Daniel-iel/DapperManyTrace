using System.Data.Common;
using DapperMany.Trace.Sample.Configuration;
using Microsoft.Data.SqlClient;

namespace DapperMany.Trace.Sample.Database.Providers;

public sealed class SqlServerDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    public SqlServerDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.SqlServer;
    }

    public DatabaseProviderKind Kind => DatabaseProviderKind.SqlServer;

    public string SlowQuerySql => """
        WITH N AS (
            SELECT CAST(1 AS BIGINT) AS x
            UNION ALL
            SELECT x + 1 FROM N WHERE x < 5000000
        )
        SELECT SUM(x) FROM N
        OPTION (MAXRECURSION 0)
        """;

    public DbConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }

    public Task InitializeAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
