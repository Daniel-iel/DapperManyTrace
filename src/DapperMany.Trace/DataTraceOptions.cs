namespace DapperMany.Trace;

/// <summary>
/// Provides configuration properties for tracing database queries.
/// </summary>
public sealed class DataTraceOptions
{
    /// <summary>Gets or sets whether query tracing is enabled.</summary>
    public bool Enable { get; set; } = true;
    /// <summary>Gets or sets whether the SQL text is captured.</summary>
    public bool CaptureSql { get; set; } = true;
    /// <summary>Gets or sets whether execution parameters are captured.</summary>
    public bool CaptureParameters { get; set; }
    /// <summary>Gets or sets the slow-query threshold in milliseconds.</summary>
    public double SlowQueryThresholdMs { get; set; } = 500;
    /// <summary>Gets or sets whether the HTML dashboard is enabled.</summary>
    public bool Dashboard { get; set; }
    /// <summary>Gets or sets the output format used by tracing sinks.</summary>
    public string Output { get; set; } = "json";

    /// <summary>
    /// Converts this configuration into runtime query-monitor options.
    /// </summary>
    /// <returns>The runtime options represented by this instance.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <see cref="SlowQueryThresholdMs"/> is negative.
    /// </exception>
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
