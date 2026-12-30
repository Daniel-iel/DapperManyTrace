namespace CodeGenerator.QueryMonitor;

public sealed class QueryMonitorOptions
{
    public bool Enabled { get; set; } = true;
    public bool CaptureParameters { get; set; }
    public bool CaptureSql { get; set; } = true;
    public TimeSpan SlowQueryThreshold { get; set; } = TimeSpan.FromMilliseconds(500);
}
