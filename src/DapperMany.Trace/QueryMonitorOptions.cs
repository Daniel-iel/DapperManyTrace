namespace DapperMany.Trace;

/// <summary>
/// Defines runtime behavior and capture settings for query monitoring.
/// </summary>
public sealed class QueryMonitorOptions
{
    /// <summary>Gets or sets whether query monitoring is enabled.</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>Gets or sets whether execution parameters are captured.</summary>
    public bool CaptureParameters { get; set; }
    /// <summary>Gets or sets whether SQL text is captured.</summary>
    public bool CaptureSql { get; set; } = true;
    /// <summary>Gets or sets the duration at which an execution is classified as slow.</summary>
    public TimeSpan SlowQueryThreshold { get; set; } = TimeSpan.FromMilliseconds(500);
}
