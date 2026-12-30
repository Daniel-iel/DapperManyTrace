using System.Threading.Channels;

namespace CodeGenerator.QueryMonitor.Sinks;

public sealed class BoundedQueryMonitorSink : IQueryMonitorSink, IDisposable
{
    private readonly IQueryMonitorSink _inner;
    private readonly Channel<QueryExecution> _channel;
    private readonly Task _consumer;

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

    public void Record(QueryExecution execution)
    {
        _channel.Writer.TryWrite(execution);
    }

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

    public void Dispose()
    {
        _channel.Writer.TryComplete();
        _consumer.GetAwaiter().GetResult();
    }
}
