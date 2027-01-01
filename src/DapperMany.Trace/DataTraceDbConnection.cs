using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace DapperMany.Trace;

/// <summary>
/// Wraps a database connection and creates tracing database commands.
/// </summary>
public sealed class DataTraceDbConnection : DbConnection
{
    private readonly DbConnection _inner;
    private readonly Func<string, bool>? _sqlFilter;

    /// <summary>
    /// Initializes a traced database connection.
    /// </summary>
    /// <param name="inner">The connection to wrap.</param>
    /// <param name="sqlFilter">An optional predicate used to filter SQL statements.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> is <see langword="null"/>.</exception>
    public DataTraceDbConnection(
        DbConnection inner,
        Func<string, bool>? sqlFilter = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _sqlFilter = sqlFilter;
    }

    /// <summary>Gets the underlying database connection.</summary>
    public DbConnection InnerConnection => _inner;

    /// <inheritdoc/>
    [AllowNull]
    public override string ConnectionString
    {
        get => _inner.ConnectionString;
        set => _inner.ConnectionString = value;
    }

    /// <inheritdoc/>
    public override string Database => _inner.Database;
    /// <inheritdoc/>
    public override string DataSource => _inner.DataSource;
    /// <inheritdoc/>
    public override string ServerVersion => _inner.ServerVersion;
    /// <inheritdoc/>
    public override int ConnectionTimeout => _inner.ConnectionTimeout;
    /// <inheritdoc/>
    public override ConnectionState State => _inner.State;

    /// <inheritdoc/>
    public override void ChangeDatabase(string databaseName) =>
        _inner.ChangeDatabase(databaseName);

    /// <inheritdoc/>
    public override void Close() => _inner.Close();
    /// <inheritdoc/>
    public override void Open() => _inner.Open();

    /// <inheritdoc/>
    public override Task OpenAsync(CancellationToken cancellationToken) =>
        _inner.OpenAsync(cancellationToken);

    /// <inheritdoc/>
    public override void EnlistTransaction(System.Transactions.Transaction? transaction) =>
        _inner.EnlistTransaction(transaction);

    /// <inheritdoc/>
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        _inner.BeginTransaction(isolationLevel);

    /// <inheritdoc/>
    protected override DbCommand CreateDbCommand() =>
        new DataTraceDbCommand(_inner.CreateCommand(), _sqlFilter);

    /// <inheritdoc/>
    public override async Task CloseAsync()
    {
        await _inner.CloseAsync().ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async Task<DataTable> GetSchemaAsync(
        string collectionName,
        CancellationToken cancellationToken = default)
    {
        return await _inner.GetSchemaAsync(collectionName, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public override async ValueTask DisposeAsync()
    {
        await _inner.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }
}
