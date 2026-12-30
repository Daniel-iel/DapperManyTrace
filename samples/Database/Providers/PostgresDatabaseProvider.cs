using System.Data.Common;
using DataTrace.Sample.Configuration;
using Npgsql;

namespace DataTrace.Sample.Database.Providers;

public sealed class PostgresDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    public PostgresDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.Postgres;
    }

    public DatabaseProviderKind Kind => DatabaseProviderKind.Postgres;

    public string SlowQuerySql =>
        "SELECT COALESCE(SUM(x), 0) FROM generate_series(1, 5000000) AS x";

    public DbConnection CreateConnection()
    {
        return new NpgsqlConnection(_connectionString);
    }

    public Task InitializeAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
