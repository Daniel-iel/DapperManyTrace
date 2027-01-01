using CodeGenerator.QueryMonitor;

namespace DataTrace.Sample.Output;

public sealed class CompositeQueryMonitorSink : IQueryMonitorSink
{
    private readonly IReadOnlyList<IQueryMonitorSink> _sinks;

    public CompositeQueryMonitorSink(IReadOnlyList<IQueryMonitorSink> sinks)
    {
        _sinks = sinks;
    }

    public void Record(QueryExecution execution)
    {
        foreach (var sink in _sinks)
        {
            sink.Record(execution);
        }
    }
}
