using System.Threading.Channels;

namespace DapperMany.Trace.Sinks;

/// <summary>
/// Wraps a query monitor sink in a bounded asynchronous channel.
/// </summary>
public sealed class BoundedQueryMonitorSink : IQueryMonitorSink, IDisposable
{
    private readonly IQueryMonitorSink _inner;
    private readonly Channel<QueryExecution> _channel;
    private readonly Task _consumer;

    /// <summary>
    /// Initializes an asynchronous bounded sink.
    /// </summary>
    /// <param name="inner">The sink that receives drained executions.</param>
    /// <param name="capacity">The maximum number of queued executions.</param>
    /// <exception cref="ArgumentNullException"><paramref name="inner"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity"/> is not positive.</exception>
    public BoundedQueryMonitorSink(IQueryMonitorSink inner, int capacity = 1000)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _channel = Channel.CreateBounded<QueryExecution>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
        _consumer = ConsumeAsync();
    }

    /// <inheritdoc/>
    public void Record(QueryExecution execution)
    {
        _channel.Writer.TryWrite(execution);
    }

    /// <summary>Consumes queued executions and forwards them to the underlying sink.</summary>
    private async Task ConsumeAsync()
    {
        await foreach (var execution in _channel.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                _inner.Record(execution);
            }
            catch
            {
                // Observability failures must never affect the application.
            }
        }
    }

    /// <summary>
    /// Stops the queue and waits for already queued executions to be delivered.
    /// </summary>
    public void Dispose()
    {
        _channel.Writer.TryComplete();
        _consumer.GetAwaiter().GetResult();
    }
}
