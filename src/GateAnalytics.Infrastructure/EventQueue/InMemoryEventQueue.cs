using System.Threading.Channels;
using GateAnalytics.Application.Abstractions;
using GateAnalytics.Application.Models;

namespace GateAnalytics.Infrastructure.EventQueue;

/// <summary>
/// Thread-safe in-memory implementation of IEventQueue using System.Threading.Channels.
/// </summary>
public sealed class InMemoryEventQueue : IEventQueue
{
    private readonly Channel<SensorEvent> _channel;

    /// <summary>
    /// Queue storing events in memory with configurable capacity.
    /// </summary>
    /// <param name="capacity">
    /// Max number of events the queue can hold.
    /// </param>
    public InMemoryEventQueue(int capacity = 100)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                "Capacity must be at least one"
            );

        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false,
        };

        _channel = Channel.CreateBounded<SensorEvent>(options);
    }

    /// <inheritdoc />
    public async ValueTask WriteAsync(
        SensorEvent @event,
        CancellationToken cancellationToken = default
    )
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        try
        {
            await _channel.Writer.WriteAsync(@event, cancellationToken).ConfigureAwait(false);
        }
        catch (ChannelClosedException)
        {
            throw new InvalidOperationException("Cannot write to a completed event queue.");
        }
    }

    /// <inheritdoc />
    public async ValueTask<SensorEvent> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _channel.Reader.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ChannelClosedException)
        {
            // Channel is completed and no more items available
            throw new InvalidOperationException(
                "Cannot read from a completed event queue with no remaining items."
            );
        }
    }

    /// <inheritdoc />
    public void CompleteWriter()
    {
        _channel.Writer.Complete();
    }
}
