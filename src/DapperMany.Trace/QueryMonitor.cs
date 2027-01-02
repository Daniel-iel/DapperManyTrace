using System.Data;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.CompilerServices;

namespace DapperMany.Trace;

/// <summary>
/// Provides global query-monitor configuration and manual or automatic execution tracking.
/// </summary>
public static class QueryMonitor
{
    private static readonly object SyncRoot = new();
    private static QueryMonitorOptions _options = new();
    private static IQueryMonitorSink? _sink;

    /// <summary>
    /// Gets or sets the active query-monitor options.
    /// </summary>
    /// <exception cref="ArgumentNullException">A null options value is assigned.</exception>
    public static QueryMonitorOptions Options
    {
        get
        {
            lock (SyncRoot)
            {
                return _options;
            }
        }
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            lock (SyncRoot)
            {
                _options = value;
            }
        }
    }

    /// <summary>
    /// Gets or sets the sink that receives completed query executions.
    /// </summary>
    public static IQueryMonitorSink? Sink
    {
        get
        {
            lock (SyncRoot)
            {
                return _sink;
            }
        }
        set
        {
            lock (SyncRoot)
            {
                _sink = value;
            }
        }
    }

    /// <summary>
    /// Executes an operation synchronously and records its query execution.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="connection">The database connection associated with the operation.</param>
    /// <param name="sql">The SQL text associated with the operation.</param>
    /// <param name="operation">The operation name.</param>
    /// <param name="execution">The synchronous operation to execute.</param>
    /// <param name="parameters">Optional parameters to capture.</param>
    /// <param name="methodName">The calling method name supplied by the compiler.</param>
    /// <param name="classPath">The calling file path supplied by the compiler.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="connection"/> or <paramref name="execution"/> is <see langword="null"/>.
    /// </exception>
    public static T Track<T>(
        IDbConnection connection,
        string sql,
        string operation,
        Func<T> execution,
        object? parameters = null,
        [CallerMemberName] string methodName = "",
        [CallerFilePath] string classPath = "")
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(execution);

        var options = Options;
        var sink = Sink;
        if (!options.Enabled || sink is null)
        {
            return execution();
        }

        var startedAt = DateTimeOffset.UtcNow;
        var startedTimestamp = Stopwatch.GetTimestamp();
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
            ExceptionDispatchInfo.Capture(exceptionCaught).Throw();
            throw;
        }
        finally
        {
            var duration = GetElapsedTime(startedTimestamp);
            Record(options, sink, methodName, classPath, operation, sql, parameters,
                startedAt, duration, success, exception);
        }

        return result;
    }

    /// <summary>
    /// Executes an operation asynchronously and records its query execution.
    /// </summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="connection">The database connection associated with the operation.</param>
    /// <param name="sql">The SQL text associated with the operation.</param>
    /// <param name="operation">The operation name.</param>
    /// <param name="execution">The asynchronous operation to execute.</param>
    /// <param name="parameters">Optional parameters to capture.</param>
    /// <param name="methodName">The calling method name supplied by the compiler.</param>
    /// <param name="classPath">The calling file path supplied by the compiler.</param>
    /// <returns>A task containing the operation result.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="connection"/> or <paramref name="execution"/> is <see langword="null"/>.
    /// </exception>
    public static async Task<T> TrackAsync<T>(
        IDbConnection connection,
        string sql,
        string operation,
        Func<Task<T>> execution,
        object? parameters = null,
        [CallerMemberName] string methodName = "",
        [CallerFilePath] string classPath = "")
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(execution);

        var options = Options;
        var sink = Sink;
        if (!options.Enabled || sink is null)
        {
            return await execution().ConfigureAwait(false);
        }

        var startedAt = DateTimeOffset.UtcNow;
        var startedTimestamp = Stopwatch.GetTimestamp();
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
            ExceptionDispatchInfo.Capture(exceptionCaught).Throw();
            throw;
        }
        finally
        {
            var duration = GetElapsedTime(startedTimestamp);
            Record(options, sink, methodName, classPath, operation, sql, parameters,
                startedAt, duration, success, exception);
        }

        return result;
    }

    /// <summary>
    /// Records an execution detected through the ADO.NET wrapper classes.
    /// </summary>
    /// <param name="sql">The SQL text associated with the operation.</param>
    /// <param name="operation">The database operation name.</param>
    /// <param name="duration">The elapsed execution duration.</param>
    /// <param name="success">Whether execution completed successfully.</param>
    /// <param name="exception">The exception type name, if execution failed.</param>
    /// <param name="recordsAffected">The number of affected records, if available.</param>
    /// <param name="recordsRead">The number of read records, if available.</param>
    internal static void RecordAutomatic(
        string sql,
        string operation,
        TimeSpan duration,
        bool success,
        string? exception,
        long? recordsAffected = null,
        long? recordsRead = null)
    {
        var options = Options;
        var sink = Sink;
        if (!options.Enabled || sink is null)
        {
            return;
        }

        var caller = GetAutomaticCaller();
        var execution = new QueryExecution(
            caller.methodName,
            caller.className,
            operation,
            options.CaptureSql ? sql : "",
            duration,
            success,
            exception,
            DateTimeOffset.UtcNow,
            recordsAffected,
            recordsRead);

        try
        {
            sink.Record(execution);
        }
        catch
        {
            // Observability failures must never affect the application.
        }
    }

    /// <summary>
    /// Searches the call stack for the first application method outside known framework and library frames.
    /// </summary>
    /// <returns>The inferred class and method names.</returns>
    private static (string className, string methodName) GetAutomaticCaller()
    {
        var trace = new StackTrace(fNeedFileInfo: false);
        foreach (var frame in trace.GetFrames() ?? Array.Empty<StackFrame>())
        {
            var method = frame.GetMethod();
            var declaringType = method?.DeclaringType;
            if (declaringType is null)
            {
                continue;
            }

            var assemblyName = declaringType.Assembly.GetName().Name ?? "";
            var fullName = declaringType.FullName ?? declaringType.Name;
            if (assemblyName.StartsWith("System", StringComparison.Ordinal) ||
                assemblyName.StartsWith("Microsoft", StringComparison.Ordinal) ||
                assemblyName.StartsWith("DapperMany.Trace", StringComparison.Ordinal) ||
                assemblyName.StartsWith("Npgsql", StringComparison.Ordinal) ||
                assemblyName.StartsWith("MySqlConnector", StringComparison.Ordinal) ||
                assemblyName.Equals("Microsoft.Data.SqlClient", StringComparison.Ordinal) ||
                fullName.StartsWith("Dapper.", StringComparison.Ordinal) ||
                fullName == "Dapper.SqlMapper")
            {
                continue;
            }

            var nestedIndex = fullName.IndexOf("+<", StringComparison.Ordinal);
            if (nestedIndex >= 0)
            {
                var declaringClass = fullName.Substring(0, nestedIndex);
                var asyncName = fullName.Substring(nestedIndex + 2);
                var methodSeparator = asyncName.IndexOf('>');
                var asyncMethodName = methodSeparator > 0
                    ? asyncName.Substring(0, methodSeparator)
                    : asyncName;
                asyncMethodName = asyncMethodName.Trim('<', '>', '$');
                if (string.Equals(asyncMethodName, "Main", StringComparison.Ordinal))
                {
                    return (declaringClass, "Main");
                }
                return (declaringClass, asyncMethodName);
            }

            return (fullName, method?.Name ?? "Unknown");
        }

        return ("Unknown", "Unknown");
    }

    /// <summary>Creates and records a query execution using the supplied capture settings.</summary>
    /// <param name="options">The active monitoring options.</param>
    /// <param name="sink">The destination sink.</param>
    /// <param name="methodName">The caller method name.</param>
    /// <param name="classPath">The caller file path.</param>
    /// <param name="operation">The database operation name.</param>
    /// <param name="sql">The SQL text.</param>
    /// <param name="parameters">The optional parameter object.</param>
    /// <param name="startedAt">The execution start timestamp.</param>
    /// <param name="duration">The execution duration.</param>
    /// <param name="success">Whether execution succeeded.</param>
    /// <param name="exception">The exception type name, if any.</param>
    private static void Record(
        QueryMonitorOptions options,
        IQueryMonitorSink sink,
        string methodName,
        string classPath,
        string operation,
        string sql,
        object? parameters,
        DateTimeOffset startedAt,
        TimeSpan duration,
        bool success,
        string? exception)
    {
        var execution = new QueryExecution(
            string.IsNullOrEmpty(methodName) ? "Unknown" : methodName,
            GetClassName(classPath),
            operation,
            options.CaptureSql ? sql : "",
            duration,
            success,
            exception,
            startedAt,
            Parameters: options.CaptureParameters ? CaptureParameters(parameters) : null);

        try
        {
            sink.Record(execution);
        }
        catch
        {
            // Observability failures must never affect the application.
        }
    }

    /// <summary>Converts a Stopwatch timestamp delta into elapsed time.</summary>
    /// <param name="startedTimestamp">The timestamp captured before execution.</param>
    /// <returns>The elapsed time.</returns>
    private static TimeSpan GetElapsedTime(long startedTimestamp)
    {
        var elapsedTicks = Stopwatch.GetTimestamp() - startedTimestamp;
        var elapsedMilliseconds = elapsedTicks * 1000.0 / Stopwatch.Frequency;
        return TimeSpan.FromMilliseconds(elapsedMilliseconds);
    }

    /// <summary>Extracts a class name from a caller file path.</summary>
    /// <param name="classPath">The caller source file path.</param>
    /// <returns>The file name without extension, or <c>Unknown</c> when unavailable.</returns>
    private static string GetClassName(string classPath)
    {
        if (string.IsNullOrWhiteSpace(classPath))
        {
            return "Unknown";
        }

        var fileName = Path.GetFileNameWithoutExtension(classPath);
        return string.IsNullOrEmpty(fileName) ? "Unknown" : fileName;
    }

    /// <summary>Serializes parameters for capture when JSON serialization succeeds.</summary>
    /// <param name="parameters">The parameter object to serialize.</param>
    /// <returns>A JSON string, or <see langword="null"/> when serialization is not possible.</returns>
    private static string? CaptureParameters(object? parameters)
    {
        if (parameters is null)
        {
            return null;
        }

        try
        {
            return System.Text.Json.JsonSerializer.Serialize(parameters);
        }
        catch
        {
            return null;
        }
    }
}
