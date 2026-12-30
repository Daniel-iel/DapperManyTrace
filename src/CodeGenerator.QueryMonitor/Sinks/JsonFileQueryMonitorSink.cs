using System.Text;
using System.Text.Json;

namespace CodeGenerator.QueryMonitor.Sinks;

public sealed class JsonFileQueryMonitorSink : IQueryMonitorSink
{
    private readonly object _sync = new();
    private readonly string _filePath;

    public JsonFileQueryMonitorSink(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    public void Record(QueryExecution execution)
    {
        var json = JsonSerializer.Serialize(execution);
        lock (_sync)
        {
            File.AppendAllText(_filePath, json + Environment.NewLine, Encoding.UTF8);
        }
    }
}
