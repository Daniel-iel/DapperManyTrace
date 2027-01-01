using DapperMany.Trace.Sample.Configuration;

namespace DapperMany.Trace.Sample.Database;

public sealed class DatabaseProviderFactory
{
    private readonly IReadOnlyDictionary<DatabaseProviderKind, IDatabaseProvider> _providers;

    public DatabaseProviderFactory(
        IEnumerable<IDatabaseProvider> providers)
    {
        _providers = providers.ToDictionary(provider => provider.Kind);
    }

    public IDatabaseProvider Resolve(string providerName)
    {
        var normalized = providerName.Trim().ToLowerInvariant();
        var kind = normalized switch
        {
            "sqlite" => DatabaseProviderKind.Sqlite,
            "sqlserver" or "sql-server" or "mssql" => DatabaseProviderKind.SqlServer,
            "postgres" or "postgresql" => DatabaseProviderKind.Postgres,
            "mysql" => DatabaseProviderKind.MySql,
            _ => throw new UnsupportedDatabaseProviderException(providerName)
        };

        if (!_providers.TryGetValue(kind, out var provider))
        {
            throw new UnsupportedDatabaseProviderException(providerName);
        }

        return provider;
    }
}
