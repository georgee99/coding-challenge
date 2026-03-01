namespace GateAnalytics.Application.Analytics.Queries;

/// <summary>
/// Query parameters for retrieving gate analytics data.
/// All filters are optional and can be combined.
/// </summary>
public sealed record GetAnalyticsQuery
{
    /// <summary>
    /// Gate Filter (e.g., "Gate A").
    /// </summary>
    public string? Gate { get; init; }

    /// <summary>
    /// Event Type Filter ("enter" or "leave", case-insensitive)
    /// </summary>
    public string? Type { get; init; }

    /// <summary>
    /// Start Time Filter UTC
    /// </summary>
    public DateTimeOffset? StartTime { get; init; }

    /// <summary>
    /// End Time Filter UTC
    /// </summary>
    public DateTimeOffset? EndTime { get; init; }
}
