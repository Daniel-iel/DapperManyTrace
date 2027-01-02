using DapperMany.Trace.Sample.Configuration;

namespace DapperMany.Trace.Sample.Database;

/// <summary>Resolves database providers for names accepted by the sample.</summary>
public sealed class DatabaseProviderFactory
{
    private readonly IReadOnlyDictionary<DatabaseProviderKind, IDatabaseProvider> _providers;

    /// <summary>Initializes the provider factory.</summary>
    /// <param name="providers">The provider implementations to register.</param>
    public DatabaseProviderFactory(
        IEnumerable<IDatabaseProvider> providers)
    {
        _providers = providers.ToDictionary(provider => provider.Kind);
    }

    /// <summary>Resolves a provider by normalized provider name.</summary>
    /// <param name="providerName">The configured provider name.</param>
    /// <returns>The matching database provider.</returns>
    /// <exception cref="UnsupportedDatabaseProviderException">The provider name is unknown or not registered.</exception>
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
