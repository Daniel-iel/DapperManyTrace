namespace CodeGenerator.QueryMonitor;

public readonly record struct QueryExecutionContext(
    string MethodName,
    string ClassName,
    string Operation,
    string Sql,
    DateTimeOffset StartedAt,
    object? Parameters);
