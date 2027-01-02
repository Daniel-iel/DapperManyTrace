namespace DapperMany.Trace;

/// <summary>
/// Defines a destination that receives completed query executions.
/// </summary>
public interface IQueryMonitorSink
{
    /// <summary>
    /// Records a completed query execution.
    /// </summary>
    /// <param name="execution">The completed execution data to record.</param>
    void Record(QueryExecution execution);
}
