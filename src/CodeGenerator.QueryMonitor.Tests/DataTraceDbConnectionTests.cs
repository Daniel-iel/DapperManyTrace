using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using CodeGenerator.QueryMonitor;

namespace CodeGenerator.QueryMonitor.Tests;

public sealed class DataTraceDbConnectionTests
{
    [Fact]
    public async Task CreateCommand_ExecuteAsync_RecordsWithoutExplicitTrackAsync()
    {
        var sink = new RecordingSink();
        QueryMonitor.Options = new QueryMonitorOptions();
        QueryMonitor.Sink = sink;

        await using var inner = new FakeDbConnection();
        await inner.OpenAsync();
        await using var connection = new DataTraceDbConnection(inner);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";

        var result = await command.ExecuteScalarAsync();

        Assert.Equal(1, result);
        Assert.Single(sink.Executions);
        Assert.True(sink.Executions[0].Success);
        Assert.Equal("SELECT 1", sink.Executions[0].Sql);
        Assert.Equal("ExecuteScalarAsync", sink.Executions[0].Operation);
    }

    [Fact]
    public async Task CreateCommand_Exception_RecordsFailureAndPreservesException()
    {
        var sink = new RecordingSink();
        QueryMonitor.Options = new QueryMonitorOptions();
        QueryMonitor.Sink = sink;

        await using var inner = new FakeDbConnection { ThrowOnExecute = true };
        await inner.OpenAsync();
        await using var connection = new DataTraceDbConnection(inner);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT broken";

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await command.ExecuteScalarAsync());

        Assert.Single(sink.Executions);
        Assert.False(sink.Executions[0].Success);
        Assert.Equal(typeof(InvalidOperationException).FullName, sink.Executions[0].Exception);
    }

    private sealed class RecordingSink : IQueryMonitorSink
    {
        public List<QueryExecution> Executions { get; } = new();

        public void Record(QueryExecution execution)
        {
            Executions.Add(execution);
        }
    }

    private sealed class FakeDbConnection : DbConnection
    {
        public bool ThrowOnExecute { get; init; }
        private ConnectionState _state = ConnectionState.Closed;

        [AllowNull]
        public override string ConnectionString { get; set; } = "";
        public override string Database => "";
        public override string DataSource => "";
        public override string ServerVersion => "";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;
        public override Task OpenAsync(CancellationToken cancellationToken)
        {
            Open();
            return Task.CompletedTask;
        }

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            throw new NotSupportedException();

        protected override DbCommand CreateDbCommand() =>
            new FakeDbCommand(this);
    }

    private sealed class FakeDbCommand : DbCommand
    {
        private readonly FakeDbConnection _connection;

        public FakeDbCommand(FakeDbConnection connection)
        {
            _connection = connection;
        }

        [AllowNull]
        public override string CommandText { get; set; } = "";
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection
        {
            get => _connection;
            set { }
        }

        protected override DbParameterCollection DbParameterCollection =>
            throw new NotSupportedException();

        protected override DbTransaction? DbTransaction
        {
            get => null;
            set { }
        }

        public override void Cancel() { }
        public override int ExecuteNonQuery() => 1;
        public override object? ExecuteScalar() =>
            _connection.ThrowOnExecute
                ? throw new InvalidOperationException("database failure")
                : 1;

        public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken) =>
            Task.FromResult(ExecuteScalar());

        protected override DbParameter CreateDbParameter() =>
            throw new NotSupportedException();

        public override void Prepare() { }

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
            throw new NotSupportedException();

        protected override Task<DbDataReader> ExecuteDbDataReaderAsync(
            CommandBehavior behavior,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
