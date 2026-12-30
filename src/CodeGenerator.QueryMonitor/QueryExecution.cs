namespace CodeGenerator.QueryMonitor;

public sealed record QueryExecution(
    string MethodName,
    string ClassName,
    string Operation,
    string Sql,
    TimeSpan Duration,
    bool Success,
    string? Exception,
    DateTimeOffset StartedAt,
    long? RecordsAffected = null,
    long? RecordsRead = null,
    string? Parameters = null);
