using System.Data;
using System.Diagnostics.CodeAnalysis;
using CodeGenerator.QueryMonitor;
using QueryMonitorType = CodeGenerator.QueryMonitor.QueryMonitor;

namespace CodeGenerator.Tests;

public sealed class QueryMonitorTests
{
    [Fact]
    public void Track_Success_ReturnsValueAndRecordsExecution()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions();
        QueryMonitorType.Sink = sink;

        var result = QueryMonitorType.Track(
            new TestDbConnection(),
            "SELECT 1",
            "ExecuteScalar",
            () => 42);

        Assert.Equal(42, result);
        Assert.Single(sink.Executions);
        Assert.True(sink.Executions[0].Success);
        Assert.Equal("SELECT 1", sink.Executions[0].Sql);
        Assert.Equal("ExecuteScalar", sink.Executions[0].Operation);
    }

    [Fact]
    public async Task TrackAsync_Success_AwaitsTaskAndRecordsExecution()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions();
        QueryMonitorType.Sink = sink;

        var result = await QueryMonitorType.TrackAsync(
            new TestDbConnection(),
            "SELECT 1",
            "QueryAsync",
            async () =>
            {
                await Task.Delay(10);
                return "ok";
            });

        Assert.Equal("ok", result);
        Assert.Single(sink.Executions);
        Assert.True(sink.Executions[0].Success);
    }

    [Fact]
    public void Track_Exception_PreservesExceptionAndRecordsFailure()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions();
        QueryMonitorType.Sink = sink;

        var thrown = Assert.Throws<InvalidOperationException>(() =>
            QueryMonitorType.Track<int>(
                new TestDbConnection(),
                "SELECT",
                "Execute",
                () => throw new InvalidOperationException("database failure")));

        Assert.Equal("database failure", thrown.Message);
        Assert.Single(sink.Executions);
        Assert.False(sink.Executions[0].Success);
        Assert.Equal(typeof(InvalidOperationException).FullName, sink.Executions[0].Exception);
    }

    [Fact]
    public async Task TrackAsync_Exception_PreservesExceptionAndRecordsFailure()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions();
        QueryMonitorType.Sink = sink;

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            QueryMonitorType.TrackAsync(
                new TestDbConnection(),
                "SELECT",
                "QueryAsync",
                () => Task.FromException<int>(new InvalidOperationException("database failure"))));

        Assert.Equal("database failure", thrown.Message);
        Assert.Single(sink.Executions);
        Assert.False(sink.Executions[0].Success);
    }

    [Fact]
    public void Track_WhenDisabled_ExecutesOnceAndDoesNotRecord()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions { Enabled = false };
        QueryMonitorType.Sink = sink;
        var executions = 0;

        var result = QueryMonitorType.Track(
            new TestDbConnection(),
            "SELECT",
            "ExecuteScalar",
            () =>
            {
                executions++;
                return 7;
            });

        Assert.Equal(7, result);
        Assert.Equal(1, executions);
        Assert.Empty(sink.Executions);
    }

    [Fact]
    public void Track_WhenSinkThrows_QueryResultIsPreserved()
    {
        QueryMonitorType.Options = new QueryMonitorOptions();
        QueryMonitorType.Sink = new ThrowingSink();

        var result = QueryMonitorType.Track(
            new TestDbConnection(),
            "SELECT",
            "ExecuteScalar",
            () => 9);

        Assert.Equal(9, result);
    }

    [Fact]
    public void Track_CaptureDisabled_OmitsSqlAndParameters()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions
        {
            CaptureSql = false,
            CaptureParameters = false
        };
        QueryMonitorType.Sink = sink;

        QueryMonitorType.Track(
            new TestDbConnection(),
            "SELECT @Id",
            "Query",
            () => 1,
            new { Id = 10 });

        Assert.Equal("", sink.Executions[0].Sql);
        Assert.Null(sink.Executions[0].Parameters);
    }

    [Fact]
    public void Track_WhenParametersEnabled_SerializesParametersSafely()
    {
        var sink = new RecordingSink();
        QueryMonitorType.Options = new QueryMonitorOptions { CaptureParameters = true };
        QueryMonitorType.Sink = sink;

        QueryMonitorType.Track(
            new TestDbConnection(),
            "SELECT @Id",
            "Query",
            () => 1,
            new { Id = 10 });

        Assert.Contains("\"Id\"", sink.Executions[0].Parameters);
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

    private sealed class TestDbConnection : IDbConnection
    {
        [AllowNull]
        public string ConnectionString { get; set; } = "";
        public int ConnectionTimeout => 0;
        public string Database => "";
        public ConnectionState State => ConnectionState.Open;

        public IDbTransaction BeginTransaction() => throw new NotSupportedException();
        public IDbTransaction BeginTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();
        public void ChangeDatabase(string databaseName) { }
        public void Close() { }
        public IDbCommand CreateCommand() => throw new NotSupportedException();
        public void Dispose() { }
        public void Open() { }
    }
}
