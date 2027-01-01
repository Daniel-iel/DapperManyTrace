namespace CodeGenerator.QueryMonitor.Tests;

public sealed class JsonFileQueryMonitorSinkTests
{
    [Fact]
    public void Record_AppendsEveryExecutionToTheSessionFile()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"datatrace-{Guid.NewGuid():N}");
        var filePath = Path.Combine(directory, "executions.jsonl");

        try
        {
            var sink = new CodeGenerator.QueryMonitor.Sinks.JsonFileQueryMonitorSink(filePath);
            sink.Record(CreateExecution("First"));
            sink.Record(CreateExecution("Second"));

            var lines = File.ReadAllLines(filePath);

            Assert.Equal(2, lines.Length);
            Assert.Contains("\"MethodName\":\"First\"", lines[0]);
            Assert.Contains("\"MethodName\":\"Second\"", lines[1]);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    [Fact]
    public void Constructor_TruncatesAReusedSessionFile()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"datatrace-{Guid.NewGuid():N}");
        var filePath = Path.Combine(directory, "executions.jsonl");
        Directory.CreateDirectory(directory);
        File.WriteAllText(filePath, "old session data");

        try
        {
            _ = new CodeGenerator.QueryMonitor.Sinks.JsonFileQueryMonitorSink(filePath);

            Assert.Equal(string.Empty, File.ReadAllText(filePath));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }
    }

    private static QueryExecution CreateExecution(string methodName)
    {
        return new QueryExecution(
            methodName,
            "DataTrace.Session",
            "ExecuteReaderAsync",
            "SELECT 1",
            TimeSpan.FromMilliseconds(10),
            true,
            null,
            DateTimeOffset.Parse("2027-01-01T12:00:00+00:00"));
    }
}
