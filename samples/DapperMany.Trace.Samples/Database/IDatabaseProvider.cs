using System.Data.Common;

namespace DapperMany.Trace.Sample.Database;

/// <summary>Defines provider-specific database setup and query behavior for the sample.</summary>
public interface IDatabaseProvider
{
    /// <summary>Gets the provider kind.</summary>
    DatabaseProviderKind Kind { get; }
    /// <summary>Creates a database connection for this provider.</summary>
    /// <returns>The provider-specific database connection.</returns>
    DbConnection CreateConnection();
    /// <summary>Initializes the provider-specific database schema.</summary>
    /// <param name="connection">The open database connection.</param>
    /// <param name="cancellationToken">A cancellation token for initialization.</param>
    /// <returns>A task that completes after initialization.</returns>
    Task InitializeAsync(DbConnection connection, CancellationToken cancellationToken);
    /// <summary>Gets SQL designed to produce a slow-query scenario.</summary>
    string SlowQuerySql { get; }
}
