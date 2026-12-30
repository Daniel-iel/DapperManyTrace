namespace CodeGenerator.QueryMonitor;

public sealed class DataTraceOptions
{
    public bool Enable { get; set; } = true;
    public bool CaptureSql { get; set; } = true;
    public bool CaptureParameters { get; set; }
    public double SlowQueryThresholdMs { get; set; } = 500;
    public bool Dashboard { get; set; }
    public string Output { get; set; } = "json";

    public QueryMonitorOptions ToQueryMonitorOptions()
    {
        if (SlowQueryThresholdMs < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(SlowQueryThresholdMs),
                "The slow query threshold cannot be negative.");
        }

        return new QueryMonitorOptions
        {
            Enabled = Enable,
            CaptureSql = CaptureSql,
            CaptureParameters = CaptureParameters,
            SlowQueryThreshold = TimeSpan.FromMilliseconds(SlowQueryThresholdMs)
        };
    }
}
