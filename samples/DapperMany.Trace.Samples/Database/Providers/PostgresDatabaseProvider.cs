using System.Data.Common;
using DapperMany.Trace.Sample.Configuration;
using Npgsql;

namespace DapperMany.Trace.Sample.Database.Providers;

/// <summary>Provides PostgreSQL setup and sample-query behavior.</summary>
public sealed class PostgresDatabaseProvider : IDatabaseProvider
{
    private readonly string _connectionString;

    /// <summary>Initializes the PostgreSQL provider.</summary>
    /// <param name="connectionStrings">The configured connection strings.</param>
    public PostgresDatabaseProvider(ConnectionStringsOptions connectionStrings)
    {
        _connectionString = connectionStrings.Postgres;
    }

    /// <inheritdoc/>
    public DatabaseProviderKind Kind => DatabaseProviderKind.Postgres;
    /// <inheritdoc/>
    public string SlowQuerySql =>
        "SELECT COALESCE(SUM(x), 0) FROM generate_series(1, 5000000) AS x";

    /// <inheritdoc/>
    public DbConnection CreateConnection()
    {
        return new NpgsqlConnection(_connectionString);
    }

    /// <inheritdoc/>
    public Task InitializeAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
