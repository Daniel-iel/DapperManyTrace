using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace CodeGenerator.QueryMonitor;

public sealed class DataTraceDbConnection : DbConnection
{
    private readonly DbConnection _inner;
    private readonly Func<string, bool>? _sqlFilter;

    public DataTraceDbConnection(
        DbConnection inner,
        Func<string, bool>? sqlFilter = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _sqlFilter = sqlFilter;
    }

    public DbConnection InnerConnection => _inner;

    [AllowNull]
    public override string ConnectionString
    {
        get => _inner.ConnectionString;
        set => _inner.ConnectionString = value;
    }

    public override string Database => _inner.Database;
    public override string DataSource => _inner.DataSource;
    public override string ServerVersion => _inner.ServerVersion;
    public override int ConnectionTimeout => _inner.ConnectionTimeout;
    public override ConnectionState State => _inner.State;

    public override void ChangeDatabase(string databaseName) =>
        _inner.ChangeDatabase(databaseName);

    public override void Close() => _inner.Close();
    public override void Open() => _inner.Open();

    public override Task OpenAsync(CancellationToken cancellationToken) =>
        _inner.OpenAsync(cancellationToken);

    public override void EnlistTransaction(System.Transactions.Transaction? transaction) =>
        _inner.EnlistTransaction(transaction);

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        _inner.BeginTransaction(isolationLevel);

    protected override DbCommand CreateDbCommand() =>
        new DataTraceDbCommand(_inner.CreateCommand(), _sqlFilter);

    public override async Task CloseAsync()
    {
        await _inner.CloseAsync().ConfigureAwait(false);
    }

    public override async Task<DataTable> GetSchemaAsync(
        string collectionName,
        CancellationToken cancellationToken = default)
    {
        return await _inner.GetSchemaAsync(collectionName, cancellationToken).ConfigureAwait(false);
    }

    public override async ValueTask DisposeAsync()
    {
        await _inner.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }
}
