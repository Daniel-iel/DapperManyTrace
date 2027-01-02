namespace DapperMany.Trace;

/// <summary>
/// Describes one completed database operation and its execution metadata.
/// </summary>
/// <param name="MethodName">The calling method name, when available.</param>
/// <param name="ClassName">The calling class name, when available.</param>
/// <param name="Operation">The database operation name.</param>
/// <param name="Sql">The SQL text when SQL capture is enabled.</param>
/// <param name="Duration">The elapsed execution time.</param>
/// <param name="Success">Whether the operation completed successfully.</param>
/// <param name="Exception">The exception type name when the operation failed.</param>
/// <param name="StartedAt">The UTC timestamp when the operation started.</param>
/// <param name="RecordsAffected">The number of records affected, when available.</param>
/// <param name="RecordsRead">The number of records read, when available.</param>
/// <param name="Parameters">A serialized representation of parameters, when capture is enabled.</param>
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
