namespace DapperMany.Trace;

/// <summary>
/// Contains aggregated performance metrics for a normalized query group.
/// </summary>
public sealed class QueryMetrics
{
    /// <summary>Gets or initializes the calling method name.</summary>
    public string MethodName { get; init; } = "";
    /// <summary>Gets or initializes the calling class name.</summary>
    public string ClassName { get; init; } = "";
    /// <summary>Gets or initializes the normalized SQL text.</summary>
    public string Sql { get; init; } = "";
    /// <summary>Gets or initializes the database operation name.</summary>
    public string Operation { get; init; } = "";
    /// <summary>Gets or sets the number of executions in the group.</summary>
    public long ExecutionCount { get; set; }
    /// <summary>Gets or sets the average duration in milliseconds.</summary>
    public double AverageDurationMs { get; set; }
    /// <summary>Gets or sets the minimum duration in milliseconds.</summary>
    public double MinDurationMs { get; set; }
    /// <summary>Gets or sets the maximum duration in milliseconds.</summary>
    public double MaxDurationMs { get; set; }
    /// <summary>Gets or sets the 95th percentile duration in milliseconds.</summary>
    public double P95DurationMs { get; set; }
    /// <summary>Gets or sets the 99th percentile duration in milliseconds.</summary>
    public double P99DurationMs { get; set; }
    /// <summary>Gets or sets the number of executions classified as slow.</summary>
    public long SlowQueryCount { get; set; }
    /// <summary>Gets or sets the number of failed executions.</summary>
    public long FailureCount { get; set; }
}
