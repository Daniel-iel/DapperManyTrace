namespace DapperMany.Trace;

public interface IQueryMonitorSink
{
    void Record(QueryExecution execution);
}
