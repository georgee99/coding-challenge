using GateAnalytics.Application.Models;

namespace GateAnalytics.Application.Abstractions;

public interface IEventQueue
{
    /// <summary>
    /// Writes an event to the queue asynchronously
    /// </summary>
    /// <returns>A task representing the asynchronous write operation.</returns>
    ValueTask WriteAsync(SensorEvent @event, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads an event from the queue asynchronously.
    /// This method will wait until an event is available or the cancellation token is triggered.
    /// </summary>
    ValueTask<SensorEvent> ReadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Signals that no more events will be written to the queue
    /// </summary>
    void CompleteWriter();
}
