namespace CodeGenerator.QueryMonitor.Tests;

public sealed class BoundedQueryMonitorSinkTests
{
    [Fact]
    public void Constructor_NullInnerSink_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => new CodeGenerator.QueryMonitor.Sinks.BoundedQueryMonitorSink(null!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveCapacity_ThrowsArgumentOutOfRangeException(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new CodeGenerator.QueryMonitor.Sinks.BoundedQueryMonitorSink(
                new RecordingSink(),
                capacity));
    }

    [Fact]
    public void RecordAndDispose_DeliversExecutionToInnerSink()
    {
        var inner = new RecordingSink();
        using var sink = new CodeGenerator.QueryMonitor.Sinks.BoundedQueryMonitorSink(inner);
        sink.Record(CreateExecution("SELECT 1"));
        sink.Dispose();

        Assert.Single(inner.Executions);
        Assert.Equal("SELECT 1", inner.Executions[0].Sql);
    }

    [Fact]
    public void RecordInnerSinkThrows_DisposeDoesNotSurfaceObservabilityFailure()
    {
        using var sink = new CodeGenerator.QueryMonitor.Sinks.BoundedQueryMonitorSink(
            new ThrowingSink());

        sink.Record(CreateExecution("SELECT broken"));

        var exception = Record.Exception(sink.Dispose);
        Assert.Null(exception);
    }

    [Fact]
    public void Record_WhenCapacityIsOne_DropOldestKeepsLatestExecution()
    {
        var inner = new RecordingSink();
        using var sink = new CodeGenerator.QueryMonitor.Sinks.BoundedQueryMonitorSink(inner, 1);

        sink.Record(CreateExecution("SELECT old"));
        sink.Record(CreateExecution("SELECT latest"));
        sink.Dispose();

        Assert.Contains(inner.Executions, execution => execution.Sql == "SELECT latest");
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

    private sealed class ThrowingSink : IQueryMonitorSink
    {
        public void Record(QueryExecution execution)
        {
            throw new InvalidOperationException("sink failure");
        }
    }
}
