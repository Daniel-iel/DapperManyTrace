namespace CodeGenerator.QueryMonitor.Tests;

public sealed class HtmlDashboardQueryMonitorSinkTests
{
    [Fact]
    public void Record_WritesCompleteDashboardWithExecutionData()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"datatrace-{Guid.NewGuid():N}.html");

        try
        {
            var sink = new CodeGenerator.QueryMonitor.Sinks.HtmlDashboardQueryMonitorSink(filePath);
            sink.Record(new QueryExecution(
                "GetCustomerAsync",
                "DataTrace.Sample.Repositories.CustomerRepository",
                "ExecuteReaderAsync",
                "SELECT * FROM Customers",
                TimeSpan.FromMilliseconds(42),
                true,
                null,
                DateTimeOffset.Parse("2027-01-01T12:00:00+00:00"),
                1,
                1));

            var html = File.ReadAllText(filePath);

            Assert.Contains("Execution", html);
            Assert.Contains("Captured executions", html);
            Assert.Contains("Execution duration", html);
            Assert.Contains("Operations breakdown", html);
            Assert.Contains("SELECT * FROM Customers", html);
            Assert.Contains("GetCustomerAsync", html);
            Assert.DoesNotContain("__DATA_JSON__", html);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public void Record_EncodesUnsafeExecutionTextForInlineJson()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"datatrace-{Guid.NewGuid():N}.html");

        try
        {
            var sink = new CodeGenerator.QueryMonitor.Sinks.HtmlDashboardQueryMonitorSink(filePath);
            sink.Record(new QueryExecution(
                "UnsafeMethod",
                "Unsafe.Class",
                "ExecuteReaderAsync",
                "<script>alert('sql')</script>",
                TimeSpan.FromMilliseconds(12),
                false,
                "<script>alert('error')</script>",
                DateTimeOffset.Parse("2027-01-01T12:00:00+00:00")));

            var html = File.ReadAllText(filePath);

            Assert.DoesNotContain("<script>alert('sql')</script>", html);
            Assert.DoesNotContain("<script>alert('error')</script>", html);
            Assert.Contains("\\u0027", html);
        }
        finally
        {
            File.Delete(filePath);
        }
    }

    [Fact]
    public void Record_KeepsMoreThanOneThousandExecutionsForTheSession()
    {
        var filePath = Path.Combine(Path.GetTempPath(), $"datatrace-{Guid.NewGuid():N}.html");

        try
        {
            var sink = new CodeGenerator.QueryMonitor.Sinks.HtmlDashboardQueryMonitorSink(filePath);

            for (var index = 0; index < 1001; index++)
            {
                sink.Record(new QueryExecution(
                    $"Method{index}",
                    "DataTrace.Session",
                    "ExecuteReaderAsync",
                    "SELECT 1",
                    TimeSpan.FromMilliseconds(index),
                    true,
                    null,
                    DateTimeOffset.Parse("2027-01-01T12:00:00+00:00")));
            }

            var html = File.ReadAllText(filePath);

            Assert.Contains("Method1000", html);
            Assert.Contains("Method0", html);
        }
        finally
        {
            File.Delete(filePath);
        }
    }
}
