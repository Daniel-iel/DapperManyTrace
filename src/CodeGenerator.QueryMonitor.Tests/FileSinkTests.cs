namespace CodeGenerator.QueryMonitor.Tests;

public sealed class FileSinkTests
{
    [Fact]
    public void CsvSink_AppendsEscapedSuccessAndFailureRows()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"datatrace-{Guid.NewGuid():N}.csv");

        try
        {
            var sink = new CodeGenerator.QueryMonitor.Sinks.CsvFileQueryMonitorSink(filePath);
            sink.Record(CreateExecution("SELECT \"Name\"", true));
            sink.Record(CreateExecution("SELECT Missing", false));

            var text = File.ReadAllText(filePath);

            Assert.Contains("StartedAt,ClassName", text);
            Assert.Contains("\"SELECT \"\"Name\"\"\"", text);
            Assert.Contains(",OK,\"", text);
            Assert.Contains(",FAIL,\"", text);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public void CsvSink_EmptyPath_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => new CodeGenerator.QueryMonitor.Sinks.CsvFileQueryMonitorSink(" "));
    }

    [Fact]
    public void ExcelSink_AppendsHtmlRowsAndEscapesSpecialCharacters()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"datatrace-{Guid.NewGuid():N}.xls");

        try
        {
            var sink = new CodeGenerator.QueryMonitor.Sinks.ExcelHtmlQueryMonitorSink(filePath);
            sink.Record(CreateExecution("<SELECT & FROM T>", false));

            var text = File.ReadAllText(filePath);

            Assert.Contains("<html><body><table>", text);
            Assert.Contains("&lt;SELECT &amp; FROM T&gt;", text);
            Assert.Contains("<td>FAIL</td>", text);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public void ExcelSink_EmptyPath_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => new CodeGenerator.QueryMonitor.Sinks.ExcelHtmlQueryMonitorSink(""));
    }

    [Fact]
    public void ConsoleSink_Record_DoesNotThrowForCapturedAndCapturedDisabledSql()
    {
        var previousOptions = QueryMonitor.Options;
        var originalOut = Console.Out;

        try
        {
            using var output = new StringWriter();
            Console.SetOut(output);
            QueryMonitor.Options = new QueryMonitorOptions
            {
                SlowQueryThreshold = TimeSpan.FromMilliseconds(500)
            };

            new ConsoleQueryMonitorSink().Record(CreateExecution("", true));

            Assert.Contains("[OK]", output.ToString());
            Assert.Contains("(SQL capture disabled)", output.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            QueryMonitor.Options = previousOptions;
        }
    }

    private static QueryExecution CreateExecution(string sql, bool success)
    {
        return new QueryExecution(
            "ExecuteAsync",
            "DataTrace.Repository",
            "ExecuteReaderAsync",
            sql,
            TimeSpan.FromMilliseconds(42),
            success,
            success ? null : "DatabaseFailure",
            DateTimeOffset.Parse("2027-01-01T12:00:00+00:00"),
            1,
            1);
    }
}
