namespace CodeGenerator.QueryMonitor;

public sealed class QueryMetrics
{
    public string MethodName { get; init; } = "";
    public string ClassName { get; init; } = "";
    public string Sql { get; init; } = "";
    public string Operation { get; init; } = "";
    public long ExecutionCount { get; set; }
    public double AverageDurationMs { get; set; }
    public double MinDurationMs { get; set; }
    public double MaxDurationMs { get; set; }
    public double P95DurationMs { get; set; }
    public double P99DurationMs { get; set; }
    public long SlowQueryCount { get; set; }
    public long FailureCount { get; set; }
}
