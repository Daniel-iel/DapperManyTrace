namespace CodeGenerator.QueryMonitor;

public interface IQueryMonitorSink
{
    void Record(QueryExecution execution);
}
