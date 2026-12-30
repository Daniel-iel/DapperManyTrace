using System.Text;

namespace CodeGenerator.QueryMonitor.Sinks;

public sealed class ExcelHtmlQueryMonitorSink : IQueryMonitorSink
{
    private readonly object _sync = new();
    private readonly string _filePath;

    public ExcelHtmlQueryMonitorSink(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A file path is required.", nameof(filePath));
        }

        _filePath = filePath;
    }

    public void Record(QueryExecution execution)
    {
        lock (_sync)
        {
            if (!File.Exists(_filePath))
            {
                File.WriteAllText(_filePath,
                    "<html><body><table><tr><th>StartedAt</th><th>ClassName</th><th>MethodName</th><th>Operation</th><th>SQL</th><th>DurationMs</th><th>Status</th><th>Exception</th></tr>",
                    Encoding.UTF8);
            }

            var status = execution.Success ? "OK" : "FAIL";
            var row = $"<tr><td>{Escape(execution.StartedAt.ToString("O"))}</td>" +
                      $"<td>{Escape(execution.ClassName)}</td>" +
                      $"<td>{Escape(execution.MethodName)}</td>" +
                      $"<td>{Escape(execution.Operation)}</td>" +
                      $"<td>{Escape(execution.Sql)}</td>" +
                      $"<td>{execution.Duration.TotalMilliseconds:F3}</td>" +
                      $"<td>{status}</td>" +
                      $"<td>{Escape(execution.Exception)}</td></tr>";
            File.AppendAllText(_filePath, row, Encoding.UTF8);
        }
    }

    private static string Escape(string? value)
    {
        return (value ?? "")
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}
