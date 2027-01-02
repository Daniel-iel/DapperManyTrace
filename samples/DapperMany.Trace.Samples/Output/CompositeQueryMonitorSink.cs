using DapperMany.Trace;

namespace DapperMany.Trace.Sample.Output;

/// <summary>Forwards query executions to a collection of monitor sinks.</summary>
public sealed class CompositeQueryMonitorSink : IQueryMonitorSink
{
    private readonly IReadOnlyList<IQueryMonitorSink> _sinks;

    /// <summary>Initializes the composite sink.</summary>
    /// <param name="sinks">The sinks that will receive executions.</param>
    public CompositeQueryMonitorSink(IReadOnlyList<IQueryMonitorSink> sinks)
    {
        _sinks = sinks;
    }

    /// <inheritdoc/>
    public void Record(QueryExecution execution)
    {
        foreach (var sink in _sinks)
        {
            sink.Record(execution);
        }
    }
}
