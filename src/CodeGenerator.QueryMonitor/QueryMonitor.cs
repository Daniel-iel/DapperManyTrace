using System.Data;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using System.Runtime.CompilerServices;

namespace CodeGenerator.QueryMonitor;

public static class QueryMonitor
{
    private static readonly object SyncRoot = new();
    private static QueryMonitorOptions _options = new();
    private static IQueryMonitorSink? _sink;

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
                assemblyName.StartsWith("CodeGenerator", StringComparison.Ordinal) ||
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

    private static TimeSpan GetElapsedTime(long startedTimestamp)
    {
        var elapsedTicks = Stopwatch.GetTimestamp() - startedTimestamp;
        var elapsedMilliseconds = elapsedTicks * 1000.0 / Stopwatch.Frequency;
        return TimeSpan.FromMilliseconds(elapsedMilliseconds);
    }

    private static string GetClassName(string classPath)
    {
        if (string.IsNullOrWhiteSpace(classPath))
        {
            return "Unknown";
        }

        var fileName = Path.GetFileNameWithoutExtension(classPath);
        return string.IsNullOrEmpty(fileName) ? "Unknown" : fileName;
    }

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
