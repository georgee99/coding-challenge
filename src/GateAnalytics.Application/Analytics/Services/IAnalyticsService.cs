using GateAnalytics.Application.Analytics.Dtos;
using GateAnalytics.Application.Analytics.Queries;

namespace GateAnalytics.Application.Analytics.Services;

/// <summary>
/// Service for retrieving and aggregating gate analytics data.
/// </summary>
public interface IAnalyticsService
{
    /// <summary>
    /// Retrieves aggregated sensor event data
    /// </summary>
    /// <param name="query">Query parameters for filtering the results.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of aggregated results grouped by gate and type.</returns>
    Task<IReadOnlyList<GateAnalyticsResultDto>> GetAnalyticsAsync(
        GetAnalyticsQuery query,
        CancellationToken cancellationToken = default
    );
}
