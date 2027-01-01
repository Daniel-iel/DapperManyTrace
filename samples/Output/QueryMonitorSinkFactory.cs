using CodeGenerator.QueryMonitor;
using CodeGenerator.QueryMonitor.Sinks;
using DataTrace.Sample.Reports;

namespace DataTrace.Sample.Output;

public sealed class QueryMonitorSinkFactory
{
    private readonly ExecutionReportDirectory _reportDirectory;

    public QueryMonitorSinkFactory(ExecutionReportDirectory reportDirectory)
    {
        _reportDirectory = reportDirectory;
    }

    public IQueryMonitorSink Create(DataTraceOptions options)
    {
        if (!options.Enable)
        {
            return new CompositeQueryMonitorSink(Array.Empty<IQueryMonitorSink>());
        }

        _reportDirectory.Create();

        var sinks = new List<IQueryMonitorSink>
        {
            new ConsoleQueryMonitorSink()
        };

        switch (options.Output.Trim().ToLowerInvariant())
        {
            case "json":
                sinks.Add(new JsonFileQueryMonitorSink(
                    System.IO.Path.Combine(_reportDirectory.Path, "executions.jsonl")));
                break;
            case "csv":
                sinks.Add(new CsvFileQueryMonitorSink(
                    System.IO.Path.Combine(_reportDirectory.Path, "executions.csv")));
                break;
            case "excel":
                sinks.Add(new ExcelHtmlQueryMonitorSink(
                    System.IO.Path.Combine(_reportDirectory.Path, "executions.xls")));
                break;
            default:
                throw new ArgumentException(
                    $"Unsupported DataTrace output '{options.Output}'. Use json, csv, or excel.",
                    nameof(options));
        }

        if (options.Dashboard)
        {
            sinks.Add(new HtmlDashboardQueryMonitorSink(
                System.IO.Path.Combine(_reportDirectory.Path, "dashboard.html")));
        }

        return new CompositeQueryMonitorSink(sinks);
    }
}
