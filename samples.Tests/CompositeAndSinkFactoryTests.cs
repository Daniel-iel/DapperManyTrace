using DapperMany.Trace;
using DapperMany.Trace.Sample.Output;
using DapperMany.Trace.Sample.Reports;

namespace DapperMany.Trace.Sample.Tests;

public sealed class CompositeAndSinkFactoryTests
{
    [Fact]
    public void Composite_Record_ForwardsExecutionToEverySink()
    {
        var first = new RecordingSink();
        var second = new RecordingSink();
        var composite = new CompositeQueryMonitorSink(new IQueryMonitorSink[] { first, second });

        composite.Record(CreateExecution("SELECT 1"));

        Assert.Single(first.Executions);
        Assert.Single(second.Executions);
        Assert.Equal("SELECT 1", first.Executions[0].Sql);
    }

    [Fact]
    public void Factory_EnableFalse_CreatesCompositeWithoutOutputs()
    {
        var reportDirectory = new ExecutionReportDirectory(
            new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));

        var sink = new QueryMonitorSinkFactory(reportDirectory).Create(
            new DataTraceOptions { Enable = false });

        Assert.IsType<CompositeQueryMonitorSink>(sink);
        Assert.Equal("", reportDirectory.Path);
    }

    [Fact]
    public void Factory_JsonDashboardOptions_CreateSessionJsonAndDashboard()
    {
        var reportDirectory = new ExecutionReportDirectory(DateTimeOffset.UtcNow);
        var sink = new QueryMonitorSinkFactory(reportDirectory).Create(
            new DataTraceOptions
            {
                Enable = true,
                Output = "json",
                Dashboard = true
            });

        try
        {
            sink.Record(CreateExecution("SELECT 1"));

            Assert.True(File.Exists(
                Path.Combine(reportDirectory.Path, "executions.jsonl")));
            Assert.True(File.Exists(
                Path.Combine(reportDirectory.Path, "dashboard.html")));
        }
        finally
        {
            if (Directory.Exists(reportDirectory.Path))
            {
                Directory.Delete(reportDirectory.Path, true);
            }
        }
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("excel")]
    public void Factory_SupportedFileOutputs_CreateReportFile(string output)
    {
        var reportDirectory = new ExecutionReportDirectory(DateTimeOffset.UtcNow);
        var sink = new QueryMonitorSinkFactory(reportDirectory).Create(
            new DataTraceOptions
            {
                Enable = true,
                Output = output,
                Dashboard = false
            });

        try
        {
            sink.Record(CreateExecution("SELECT 1"));

            var fileName = output == "csv" ? "executions.csv" : "executions.xls";
            Assert.True(File.Exists(Path.Combine(reportDirectory.Path, fileName)));
        }
        finally
        {
            if (Directory.Exists(reportDirectory.Path))
            {
                Directory.Delete(reportDirectory.Path, true);
            }
        }
    }

    [Fact]
    public void Factory_UnsupportedOutput_ThrowsArgumentException()
    {
        var reportDirectory = new ExecutionReportDirectory(DateTimeOffset.UtcNow);

        Assert.Throws<ArgumentException>(
            () => new QueryMonitorSinkFactory(reportDirectory).Create(
                new DataTraceOptions
                {
                    Enable = true,
                    Output = "xml"
                }));
    }

    private static QueryExecution CreateExecution(string sql)
    {
        return new QueryExecution(
            "ExecuteAsync",
            "DataTrace.Repository",
            "ExecuteReaderAsync",
            sql,
            TimeSpan.FromMilliseconds(10),
            true,
            null,
            DateTimeOffset.Parse("2027-01-01T12:00:00+00:00"));
    }

    private sealed class RecordingSink : IQueryMonitorSink
    {
        public List<QueryExecution> Executions { get; } = new();

        public void Record(QueryExecution execution)
        {
            Executions.Add(execution);
        }
    }
}
