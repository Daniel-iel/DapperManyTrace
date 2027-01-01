using DapperMany.Trace;
using DapperMany.Trace.Sinks;
using DapperMany.Trace.Sample.Reports;

namespace DapperMany.Trace.Sample.Output;

/// <summary>Creates the monitor sink and report configuration for the sample.</summary>
public sealed class QueryMonitorSinkFactory
{
    private readonly ExecutionReportDirectory _reportDirectory;

    /// <summary>Initializes the sink factory.</summary>
    /// <param name="reportDirectory">The directory that receives report output.</param>
    public QueryMonitorSinkFactory(ExecutionReportDirectory reportDirectory)
    {
        _reportDirectory = reportDirectory;
    }

    /// <summary>Creates the configured sink chain.</summary>
    /// <param name="options">The DataTrace configuration for this run.</param>
    /// <returns>The sink that receives query executions.</returns>
    /// <exception cref="ArgumentException">The configured output format is unsupported.</exception>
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
