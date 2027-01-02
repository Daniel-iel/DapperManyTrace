using System.Text;

namespace DapperMany.Trace.Sinks;

/// <summary>
/// Appends query executions to a CSV file.
/// </summary>
public sealed class CsvFileQueryMonitorSink : IQueryMonitorSink
{
    private readonly object _sync = new();
    private readonly string _filePath;

    /// <summary>
    /// Initializes a CSV file sink.
    /// </summary>
    /// <param name="filePath">The destination CSV file path.</param>
    /// <exception cref="ArgumentException">The file path is null or blank.</exception>
    public CsvFileQueryMonitorSink(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    /// <inheritdoc/>
    public void Record(QueryExecution execution)
    {
        var line = string.Join(",",
            Escape(execution.StartedAt.ToString("O")),
            Escape(execution.ClassName),
            Escape(execution.MethodName),
            Escape(execution.Operation),
            Escape(execution.Sql),
            execution.Duration.TotalMilliseconds.ToString("F3"),
            execution.Success ? "OK" : "FAIL",
            Escape(execution.Exception));

        lock (_sync)
        {
            if (!File.Exists(_filePath))
            {
                File.AppendAllText(_filePath,
                    "StartedAt,ClassName,MethodName,Operation,Sql,DurationMs,Status,Exception\n",
                    Encoding.UTF8);
            }

            File.AppendAllText(_filePath, line + Environment.NewLine, Encoding.UTF8);
        }
    }

    /// <summary>Escapes a CSV value and protects embedded quotes.</summary>
    /// <param name="value">The value to escape.</param>
    /// <returns>The value enclosed in CSV quotes with embedded quotes doubled.</returns>
    private static string Escape(string? value)
    {
        var escaped = (value ?? "").Replace("\"", "\"\"");
        return "\"" + escaped + "\"";
    }
}
