using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace CodeGenerator.QueryMonitor;

public sealed class DataTraceDbCommand : DbCommand
{
    private readonly DbCommand _inner;
    private readonly Func<string, bool>? _sqlFilter;

    public DataTraceDbCommand(
        DbCommand inner,
        Func<string, bool>? sqlFilter = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _sqlFilter = sqlFilter;
    }

    public DbCommand InnerCommand => _inner;

    [AllowNull]
    public override string CommandText
    {
        get => _inner.CommandText;
        set => _inner.CommandText = value;
    }

    public override int CommandTimeout
    {
        get => _inner.CommandTimeout;
        set => _inner.CommandTimeout = value;
    }

    public override CommandType CommandType
    {
        get => _inner.CommandType;
        set => _inner.CommandType = value;
    }

    public override bool DesignTimeVisible
    {
        get => _inner.DesignTimeVisible;
        set => _inner.DesignTimeVisible = value;
    }

    public override UpdateRowSource UpdatedRowSource
    {
        get => _inner.UpdatedRowSource;
        set => _inner.UpdatedRowSource = value;
    }

    protected override DbConnection? DbConnection
    {
        get => _inner.Connection is DbConnection connection
            ? connection
            : null;
        set => _inner.Connection = value;
    }

    protected override DbParameterCollection DbParameterCollection => _inner.Parameters;
    protected override DbTransaction? DbTransaction
    {
        get => _inner.Transaction;
        set => _inner.Transaction = value;
    }

    public override void Cancel() => _inner.Cancel();
    public override int ExecuteNonQuery() =>
        ExecuteWithTiming("ExecuteNonQuery", () => _inner.ExecuteNonQuery());
    public override object? ExecuteScalar() =>
        ExecuteWithTiming("ExecuteScalar", () => _inner.ExecuteScalar());

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        ExecuteWithTiming("ExecuteReader",
            () => _inner.ExecuteReader(behavior));

    public override Task<int> ExecuteNonQueryAsync(
        CancellationToken cancellationToken) =>
        ExecuteAsyncWithTiming("ExecuteNonQueryAsync",
            () => _inner.ExecuteNonQueryAsync(cancellationToken));

    public override Task<object?> ExecuteScalarAsync(
        CancellationToken cancellationToken) =>
        ExecuteAsyncWithTiming("ExecuteScalarAsync",
            () => _inner.ExecuteScalarAsync(cancellationToken));

    protected override Task<DbDataReader> ExecuteDbDataReaderAsync(
        CommandBehavior behavior,
        CancellationToken cancellationToken) =>
        ExecuteAsyncWithTiming("ExecuteReaderAsync",
            () => _inner.ExecuteReaderAsync(behavior, cancellationToken));

    public override void Prepare() => _inner.Prepare();
    protected override DbParameter CreateDbParameter() => _inner.CreateParameter();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }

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

    private bool ShouldMonitor()
    {
        var sql = CommandText;
        return !string.IsNullOrWhiteSpace(sql) &&
               (_sqlFilter is null || _sqlFilter(sql));
    }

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

    private static TimeSpan GetElapsedTime(long startedTimestamp)
    {
        var elapsedTicks = Stopwatch.GetTimestamp() - startedTimestamp;
        return TimeSpan.FromMilliseconds(elapsedTicks * 1000.0 / Stopwatch.Frequency);
    }
}
