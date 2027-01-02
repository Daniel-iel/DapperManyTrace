namespace DapperMany.Trace;

/// <summary>
/// Represents the caller and request context associated with a database operation.
/// </summary>
/// <param name="MethodName">The calling method name.</param>
/// <param name="ClassName">The calling class name.</param>
/// <param name="Operation">The database operation name.</param>
/// <param name="Sql">The SQL text to monitor.</param>
/// <param name="StartedAt">The timestamp when the operation started.</param>
/// <param name="Parameters">The optional parameter object associated with the operation.</param>
public readonly record struct QueryExecutionContext(
    string MethodName,
    string ClassName,
    string Operation,
    string Sql,
    DateTimeOffset StartedAt,
    object? Parameters);
