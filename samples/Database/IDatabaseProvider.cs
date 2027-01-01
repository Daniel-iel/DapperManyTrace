using System.Data.Common;

namespace DapperMany.Trace.Sample.Database;

public interface IDatabaseProvider
{
    DatabaseProviderKind Kind { get; }
    DbConnection CreateConnection();
    Task InitializeAsync(DbConnection connection, CancellationToken cancellationToken);
    string SlowQuerySql { get; }
}
