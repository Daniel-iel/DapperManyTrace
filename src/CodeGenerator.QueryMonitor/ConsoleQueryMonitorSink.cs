namespace CodeGenerator.QueryMonitor;

public sealed class ConsoleQueryMonitorSink : IQueryMonitorSink
{
    public void Record(QueryExecution execution)
    {
        var threshold = QueryMonitor.Options.SlowQueryThreshold;
        var status = execution.Duration >= threshold ? "SLOW" : "OK";
        var sql = string.IsNullOrWhiteSpace(execution.Sql) ? "(SQL capture disabled)" : execution.Sql;

        Console.WriteLine(
            $"[{status}] {execution.ClassName}.{execution.MethodName}");
        Console.WriteLine($"Duration: {execution.Duration.TotalMilliseconds:F2} ms");
        Console.WriteLine($"Operation: {execution.Operation}");
        Console.WriteLine($"SQL: {sql}");

        if (execution.Exception is not null)
        {
            Console.WriteLine($"Exception: {execution.Exception}");
        }
    }
}
