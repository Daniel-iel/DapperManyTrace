using System.Text.RegularExpressions;

namespace DapperMany.Trace;

/// <summary>
/// Aggregates query executions into normalized performance metrics.
/// </summary>
public sealed class QueryMetricsAggregator
{
    private static readonly Regex LiteralOrNumberRegex = new(
        @"'(?:''|[^'])*'|\b\d+(?:\.\d+)?\b",
        RegexOptions.CultureInvariant);

    private static readonly Regex WhitespaceRegex = new(
        @"\s+",
        RegexOptions.CultureInvariant);

    private readonly object _sync = new();
    private readonly TimeSpan _slowQueryThreshold;
    private readonly Dictionary<MetricKey, Aggregate> _aggregates = new();

    /// <summary>
    /// Initializes a query metrics aggregator.
    /// </summary>
    /// <param name="slowQueryThreshold">The duration used to classify slow executions.</param>
    public QueryMetricsAggregator(TimeSpan slowQueryThreshold)
    {
        _slowQueryThreshold = slowQueryThreshold;
    }

    /// <summary>
    /// Records a completed query execution.
    /// </summary>
    /// <param name="execution">The execution to aggregate.</param>
    public void Record(QueryExecution execution)
    {
        var normalizedSql = NormalizeSql(execution.Sql);
        var key = new MetricKey(
            execution.ClassName,
            execution.MethodName,
            normalizedSql,
            execution.Operation);

        lock (_sync)
        {
            if (!_aggregates.TryGetValue(key, out var aggregate))
            {
                aggregate = new Aggregate(
                    key.ClassName,
                    key.MethodName,
                    key.Sql,
                    key.Operation);
                _aggregates.Add(key, aggregate);
            }

            aggregate.Record(execution.Duration.TotalMilliseconds,
                execution.Duration >= _slowQueryThreshold,
                !execution.Success);
        }
    }

    /// <summary>
    /// Creates a thread-safe snapshot of the current query metrics.
    /// </summary>
    /// <returns>The aggregated metrics as an immutable read-only collection.</returns>
    public IReadOnlyList<QueryMetrics> Snapshot()
    {
        lock (_sync)
        {
            var snapshot = new List<QueryMetrics>(_aggregates.Count);
            foreach (var aggregate in _aggregates.Values)
            {
                snapshot.Add(aggregate.ToMetrics());
            }

            return snapshot;
        }
    }

    /// <summary>
    /// Normalizes SQL text by replacing literals and numbers and collapsing whitespace.
    /// </summary>
    /// <param name="sql">The SQL text to normalize.</param>
    /// <returns>The normalized SQL text, or an empty string for blank input.</returns>
    public static string NormalizeSql(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
        {
            return "";
        }

        var normalized = LiteralOrNumberRegex.Replace(sql, "?");
        return WhitespaceRegex.Replace(normalized, " ").Trim();
    }

    private readonly record struct MetricKey(
        string ClassName,
        string MethodName,
        string Sql,
        string Operation);

    private sealed class Aggregate
    {
        private readonly string _className;
        private readonly string _methodName;
        private readonly string _sql;
        private readonly string _operation;
        private readonly List<double> _durations = new();

        public Aggregate(string className, string methodName, string sql, string operation)
        {
            _className = className;
            _methodName = methodName;
            _sql = sql;
            _operation = operation;
        }

        public void Record(double durationMs, bool isSlow, bool isFailure)
        {
            _durations.Add(durationMs);
            ExecutionCount++;
            SlowQueryCount += isSlow ? 1 : 0;
            FailureCount += isFailure ? 1 : 0;
        }

        private long ExecutionCount { get; set; }
        private long SlowQueryCount { get; set; }
        private long FailureCount { get; set; }

        public QueryMetrics ToMetrics()
        {
            _durations.Sort();
            var sum = 0.0;
            foreach (var duration in _durations)
            {
                sum += duration;
            }

            var average = ExecutionCount == 0 ? 0 : sum / ExecutionCount;
            return new QueryMetrics
            {
                MethodName = _methodName,
                ClassName = _className,
                Sql = _sql,
                Operation = _operation,
                ExecutionCount = ExecutionCount,
                AverageDurationMs = average,
                MinDurationMs = _durations.Count == 0 ? 0 : _durations[0],
                MaxDurationMs = _durations.Count == 0 ? 0 : _durations[^1],
                P95DurationMs = Percentile(95),
                P99DurationMs = Percentile(99),
                SlowQueryCount = SlowQueryCount,
                FailureCount = FailureCount
            };
        }

        private double Percentile(int percentile)
        {
            if (_durations.Count == 0)
            {
                return 0;
            }

            var index = (int)Math.Ceiling(percentile / 100.0 * _durations.Count) - 1;
            index = Math.Max(0, Math.Min(index, _durations.Count - 1));
            return _durations[index];
        }
    }
}
