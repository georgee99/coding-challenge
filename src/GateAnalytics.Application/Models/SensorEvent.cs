namespace GateAnalytics.Application.Models;

/// <summary>
/// Represents a sensor event from a gate monitoring system.
/// This is the domain model used throughout the application layer.
/// </summary>
public sealed record SensorEvent
{
    /// <summary>
    /// Unique identifier for the event.
    /// </summary>
    public Guid Id { get; init; }

    /// <summary>
    /// Gate identifier (e.g., "Gate A", "Gate B").
    /// </summary>
    public required string Gate { get; init; }

    /// <summary>
    /// Event type: "enter" or "leave".
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Timestamp when the event occurred (UTC).
    /// </summary>
    public DateTimeOffset TimestampUtc { get; init; }

    /// <summary>
    /// Number of people involved in the event.
    /// </summary>
    public int NumberOfPeople { get; init; }
}
