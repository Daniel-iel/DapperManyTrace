using System.Text;

namespace CodeGenerator.QueryMonitor.Sinks;

public sealed class HtmlDashboardQueryMonitorSink : IQueryMonitorSink
{
    private readonly object _sync = new();
    private readonly string _filePath;
    private readonly List<QueryExecution> _executions = new();

    public HtmlDashboardQueryMonitorSink(string filePath)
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
            _executions.Add(execution);
            if (_executions.Count > 1000)
            {
                _executions.RemoveAt(0);
            }

            WriteDashboard();
        }
    }

    private void WriteDashboard()
    {
        var failures = _executions.Count(item => !item.Success);
        var slow = _executions.Count(item =>
            item.Duration >= QueryMonitor.Options.SlowQueryThreshold);
        var average = _executions.Count == 0
            ? 0
            : _executions.Average(item => item.Duration.TotalMilliseconds);

        var rows = new StringBuilder();
        foreach (var execution in _executions.AsEnumerable().Reverse())
        {
            var status = execution.Duration >= QueryMonitor.Options.SlowQueryThreshold
                ? "SLOW"
                : "OK";
            rows.Append("<tr>");
            rows.Append($"<td>{Escape(execution.StartedAt.ToString("O"))}</td>");
            rows.Append($"<td>{Escape(execution.ClassName)}.{Escape(execution.MethodName)}</td>");
            rows.Append($"<td>{Escape(execution.Operation)}</td>");
            rows.Append($"<td>{execution.Duration.TotalMilliseconds:F2} ms</td>");
            rows.Append($"<td>{status}</td>");
            rows.Append($"<td>{Escape(execution.Sql)}</td>");
            rows.Append($"<td>{Escape(execution.Exception)}</td>");
            rows.AppendLine("</tr>");
        }

        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <title>DataTrace Dashboard</title>
              <style>
                body { background:#0b1020; color:#e7edf7; font-family:Segoe UI,sans-serif; margin:24px; }
                .cards { display:flex; gap:16px; }
                .card { background:#151c2f; border:1px solid #293450; border-radius:10px; padding:16px; min-width:180px; }
                table { width:100%; border-collapse:collapse; margin-top:24px; background:#151c2f; }
                th,td { border-bottom:1px solid #293450; padding:10px; text-align:left; }
                th { color:#8fc8ff; }
              </style>
            </head>
            <body>
              <h1>DataTrace Dashboard</h1>
              <div class="cards">
                <div class="card"><strong>{{_executions.Count}}</strong><br>Total queries</div>
                <div class="card"><strong>{{average:F2}} ms</strong><br>Average</div>
                <div class="card"><strong>{{slow}}</strong><br>Slow queries</div>
                <div class="card"><strong>{{failures}}</strong><br>Failures</div>
              </div>
              <table>
                <thead><tr><th>Timestamp</th><th>Caller</th><th>Operation</th><th>Duration</th><th>Status</th><th>SQL</th><th>Error</th></tr></thead>
                <tbody>{{rows}}</tbody>
              </table>
            </body>
            </html>
            """;

        File.WriteAllText(_filePath, html, Encoding.UTF8);
    }

    private static string Escape(string? value)
    {
        return (value ?? "")
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }
}
