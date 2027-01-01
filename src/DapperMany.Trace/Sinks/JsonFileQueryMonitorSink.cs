using System.Text;
using System.Text.Json;

namespace DapperMany.Trace.Sinks;

/// <summary>
/// Appends query executions as JSON Lines to a file.
/// </summary>
public sealed class JsonFileQueryMonitorSink : IQueryMonitorSink
{
    private readonly object _sync = new();
    private readonly string _filePath;

    /// <summary>
    /// Initializes a JSON file sink and creates or truncates the destination file.
    /// </summary>
    /// <param name="filePath">The destination JSON Lines file path.</param>
    /// <exception cref="ArgumentException">The file path is null or blank.</exception>
    public JsonFileQueryMonitorSink(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        _filePath = filePath;
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(filePath, string.Empty, Encoding.UTF8);
    }

    /// <inheritdoc/>
    public void Record(QueryExecution execution)
    {
        var json = JsonSerializer.Serialize(execution);
        lock (_sync)
        {
            File.AppendAllText(_filePath, json + Environment.NewLine, Encoding.UTF8);
        }
    }
}
