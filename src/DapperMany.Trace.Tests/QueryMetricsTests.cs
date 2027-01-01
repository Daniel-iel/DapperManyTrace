using DapperMany.Trace;

namespace DapperMany.Trace.Tests;

public sealed class QueryMetricsTests
{
    [Fact]
    public void Snapshot_DurationsAndFailures_ComputesAllAggregateFields()
    {
        var aggregator = new QueryMetricsAggregator(TimeSpan.FromMilliseconds(500));
        aggregator.Record(CreateExecution(100, true));
        aggregator.Record(CreateExecution(600, false));
        aggregator.Record(CreateExecution(300, true));

        var metric = Assert.Single(aggregator.Snapshot());

        Assert.Equal(3, metric.ExecutionCount);
        Assert.Equal(100, metric.MinDurationMs);
        Assert.Equal(600, metric.MaxDurationMs);
        Assert.Equal(600, metric.P95DurationMs);
        Assert.Equal(600, metric.P99DurationMs);
        Assert.Equal(1, metric.SlowQueryCount);
        Assert.Equal(1, metric.FailureCount);
        Assert.Equal(1000.0 / 3.0, metric.AverageDurationMs, 2);
    }

    [Fact]
    public void Record_NormalizesSqlAndGroupsByOperation()
    {
        var aggregator = new QueryMetricsAggregator(TimeSpan.FromMilliseconds(500));
        aggregator.Record(CreateExecution(100, true, "SELECT * FROM User WHERE Id = 10"));
        aggregator.Record(CreateExecution(200, true, "SELECT * FROM User WHERE Id = 20"));

        var metric = Assert.Single(aggregator.Snapshot());

        Assert.Contains("?", metric.Sql);
        Assert.Equal(2, metric.ExecutionCount);
    }

    [Fact]
    public void NormalizeSql_MasksLiteralsNumbersAndWhitespace()
    {
        var normalized = QueryMetricsAggregator.NormalizeSql(
            "SELECT   * FROM User WHERE Name = 'O''Brien' AND Id = 1234");

        Assert.Equal("SELECT * FROM User WHERE Name = ? AND Id = ?", normalized);
    }

    [Fact]
    public async Task ParallelRecording_RemainsThreadSafe()
    {
        var aggregator = new QueryMetricsAggregator(TimeSpan.FromMilliseconds(500));
        await Task.WhenAll(Enumerable.Range(0, 100).Select(index =>
            Task.Run(() => aggregator.Record(CreateExecution(index, true)))));

        var metric = Assert.Single(aggregator.Snapshot());

        Assert.Equal(100, metric.ExecutionCount);
        Assert.InRange(metric.P95DurationMs, 0, 100);
    }

    private static QueryExecution CreateExecution(
        double durationMs,
        bool success,
        string sql = "SELECT 1")
    {
        return new QueryExecution(
            "Run",
            "Repository",
            "Query",
            sql,
            TimeSpan.FromMilliseconds(durationMs),
            success,
            success ? null : typeof(InvalidOperationException).FullName,
            DateTimeOffset.UtcNow);
    }
}
