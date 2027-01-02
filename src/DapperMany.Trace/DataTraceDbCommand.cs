using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace DapperMany.Trace;

/// <summary>
/// Wraps a database command and records synchronous and asynchronous execution timing.
/// </summary>
public sealed class DataTraceDbCommand : DbCommand
{
    private readonly DbCommand _inner;
    private readonly Func<string, bool>? _sqlFilter;

    /// <summary>
    /// Initializes a traced database command.
    /// </summary>
    /// <param name="inner">The command to wrap.</param>
    /// <param name="sqlFilter">An optional predicate used to filter SQL statements.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> is <see langword="null"/>.</exception>
    public DataTraceDbCommand(
        DbCommand inner,
        Func<string, bool>? sqlFilter = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _sqlFilter = sqlFilter;
    }

    /// <summary>Gets the underlying database command.</summary>
    public DbCommand InnerCommand => _inner;

    /// <inheritdoc/>
    [AllowNull]
    public override string CommandText
    {
        get => _inner.CommandText;
        set => _inner.CommandText = value;
    }

    /// <inheritdoc/>
    public override int CommandTimeout
    {
        get => _inner.CommandTimeout;
        set => _inner.CommandTimeout = value;
    }

    /// <inheritdoc/>
    public override CommandType CommandType
    {
        get => _inner.CommandType;
        set => _inner.CommandType = value;
    }

    /// <inheritdoc/>
    public override bool DesignTimeVisible
    {
        get => _inner.DesignTimeVisible;
        set => _inner.DesignTimeVisible = value;
    }

    /// <inheritdoc/>
    public override UpdateRowSource UpdatedRowSource
    {
        get => _inner.UpdatedRowSource;
        set => _inner.UpdatedRowSource = value;
    }

    /// <inheritdoc/>
    protected override DbConnection? DbConnection
    {
        get => _inner.Connection is DbConnection connection
            ? connection
            : null;
        set => _inner.Connection = value;
    }

    /// <inheritdoc/>
    protected override DbParameterCollection DbParameterCollection => _inner.Parameters;

    /// <inheritdoc/>
    protected override DbTransaction? DbTransaction
    {
        get => _inner.Transaction;
        set => _inner.Transaction = value;
    }

    /// <inheritdoc/>
    public override void Cancel() => _inner.Cancel();
    /// <inheritdoc/>
    public override int ExecuteNonQuery() =>
        ExecuteWithTiming("ExecuteNonQuery", () => _inner.ExecuteNonQuery());
    /// <inheritdoc/>
    public override object? ExecuteScalar() =>
        ExecuteWithTiming("ExecuteScalar", () => _inner.ExecuteScalar());

    /// <inheritdoc/>
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        ExecuteWithTiming("ExecuteReader",
            () => _inner.ExecuteReader(behavior));

    /// <inheritdoc/>
    public override Task<int> ExecuteNonQueryAsync(
        CancellationToken cancellationToken) =>
        ExecuteAsyncWithTiming("ExecuteNonQueryAsync",
            () => _inner.ExecuteNonQueryAsync(cancellationToken));

    /// <inheritdoc/>
    public override Task<object?> ExecuteScalarAsync(
        CancellationToken cancellationToken) =>
        ExecuteAsyncWithTiming("ExecuteScalarAsync",
            () => _inner.ExecuteScalarAsync(cancellationToken));

    /// <inheritdoc/>
    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(
        CommandBehavior behavior,
        CancellationToken cancellationToken) =>
        ExecuteAsyncWithTiming("ExecuteReaderAsync",
            () => _inner.ExecuteReaderAsync(behavior, cancellationToken));

    /// <inheritdoc/>
    public override void Prepare() => _inner.Prepare();
    /// <inheritdoc/>
    protected override DbParameter CreateDbParameter() => _inner.CreateParameter();

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Executes an operation synchronously and records timing and result metadata.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="operation">The operation name used in captured records.</param>
    /// <param name="execution">The operation to execute.</param>
    /// <param name="recordsRead">Optional record-read count supplied by specialized operations.</param>
    /// <returns>The operation result.</returns>
    private T ExecuteWithTiming<T>(
        string operation,
        Func<T> execution,
        long? recordsRead = null)
    {
        if (!ShouldMonitor())
        {
            return execution();
        }

        var startedTimestamp = Stopwatch.GetTimestamp();
        var startedAt = DateTimeOffset.UtcNow;
        var success = true;
        string? exception = null;
        T result = default!;

        try
        {
            result = execution();
        }
        catch (Exception exceptionCaught)
        {
            success = false;
            exception = exceptionCaught.GetType().FullName;
            throw;
        }
        finally
        {
            var duration = GetElapsedTime(startedTimestamp);
            var recordsAffected = operation.StartsWith("ExecuteNonQuery", StringComparison.Ordinal) &&
                                  result is int affected
                ? (long?)affected
                : null;
            Record(operation, duration, success, exception, startedAt, recordsAffected);
        }

        return result;
    }

    /// <summary>
    /// Executes an operation asynchronously and records timing and result metadata.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="operation">The operation name used in captured records.</param>
    /// <param name="execution">The asynchronous operation to execute.</param>
    /// <returns>A task containing the operation result.</returns>
    private async Task<T> ExecuteAsyncWithTiming<T>(
        string operation,
        Func<Task<T>> execution)
    {
        if (!ShouldMonitor())
        {
            return await execution().ConfigureAwait(false);
        }

        var startedTimestamp = Stopwatch.GetTimestamp();
        var startedAt = DateTimeOffset.UtcNow;
        var success = true;
        string? exception = null;
        T result = default!;

        try
        {
            result = await execution().ConfigureAwait(false);
        }
        catch (Exception exceptionCaught)
        {
            success = false;
            exception = exceptionCaught.GetType().FullName;
            throw;
        }
        finally
        {
            var duration = GetElapsedTime(startedTimestamp);
            var recordsAffected = operation.StartsWith("ExecuteNonQuery", StringComparison.Ordinal) &&
                                  result is int affected
                ? (long?)affected
                : null;
            Record(operation, duration, success, exception, startedAt, recordsAffected);
        }

        return result;
    }

    /// <summary>
    /// Determines whether the current SQL text passes the configured SQL filter.
    /// </summary>
    /// <returns><see langword="true"/> when monitoring should run; otherwise <see langword="false"/>.</returns>
    private bool ShouldMonitor()
    {
        var sql = CommandText;
        return !string.IsNullOrWhiteSpace(sql) &&
               (_sqlFilter is null || _sqlFilter(sql));
    }

    /// <summary>Records the operation after applying the current monitor settings.</summary>
    /// <param name="operation">The database operation name.</param>
    /// <param name="duration">The elapsed execution duration.</param>
    /// <param name="success">Whether execution completed successfully.</param>
    /// <param name="exception">The exception type name, if execution failed.</param>
    /// <param name="startedAt">The timestamp when execution started.</param>
    /// <param name="recordsAffected">The number of affected records, if available.</param>
    private void Record(
        string operation,
        TimeSpan duration,
        bool success,
        string? exception,
        DateTimeOffset startedAt,
        long? recordsAffected = null)
    {
        var options = QueryMonitor.Options;
        if (!options.Enabled)
        {
            return;
        }

        QueryMonitor.RecordAutomatic(
            CommandText,
            operation,
            duration,
            success,
            exception,
            recordsAffected);
    }

    /// <summary>Converts a high-resolution timestamp into elapsed time.</summary>
    /// <param name="startedTimestamp">The Stopwatch timestamp captured before execution.</param>
    /// <returns>The elapsed duration.</returns>
    private static TimeSpan GetElapsedTime(long startedTimestamp)
    {
        var elapsedTicks = Stopwatch.GetTimestamp() - startedTimestamp;
        return TimeSpan.FromMilliseconds(elapsedTicks * 1000.0 / Stopwatch.Frequency);
    }
}
