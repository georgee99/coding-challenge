using GateAnalytics.Application.Analytics.Dtos;
using GateAnalytics.Application.Analytics.Queries;
using GateAnalytics.Application.Analytics.Services;
using GateAnalytics.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GateAnalytics.Infrastructure.Analytics;

/// <summary>
/// Service implementation for retrieving and aggregating gate analytics data.
/// </summary>
public sealed class AnalyticsService : IAnalyticsService
{
    private readonly GateAnalyticsDbContext _dbContext;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(GateAnalyticsDbContext dbContext, ILogger<AnalyticsService> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyList<GateAnalyticsResultDto>> GetAnalyticsAsync(
        GetAnalyticsQuery query,
        CancellationToken cancellationToken = default
    )
    {
        if (query == null)
        {
            throw new ArgumentNullException(nameof(query));
        }

        var dbQuery = _dbContext.SensorEvents.AsNoTracking();

        // Just keep on adding filters with if conditions
        if (!string.IsNullOrWhiteSpace(query.Gate))
        {
            dbQuery = dbQuery.Where(e => e.Gate == query.Gate);
        }

        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            var normalizedType = query.Type.ToLowerInvariant();
            dbQuery = dbQuery.Where(e => e.Type == normalizedType);
        }

        if (query.StartTime.HasValue)
        {
            dbQuery = dbQuery.Where(e => e.TimestampUtc >= query.StartTime.Value);
        }

        if (query.EndTime.HasValue)
        {
            dbQuery = dbQuery.Where(e => e.TimestampUtc <= query.EndTime.Value);
        }

        _logger.LogInformation(
            "Executing analytics query with filters - Gate: {Gate}, Type: {Type}, StartTime: {StartTime}, EndTime: {EndTime}",
            query.Gate ?? "None",
            query.Type ?? "None",
            query.StartTime?.ToString("o") ?? "None",
            query.EndTime?.ToString("o") ?? "None"
        );

        // Group by Gate and Type, then sum number of people
        var results = await dbQuery
            .GroupBy(e => new { e.Gate, e.Type })
            .Select(g => new GateAnalyticsResultDto
            {
                Gate = g.Key.Gate,
                Type = g.Key.Type,
                NumberOfPeople = g.Sum(e => e.NumberOfPeople),
            })
            .OrderBy(r => r.Gate)
            .ThenBy(r => r.Type)
            .ToListAsync(cancellationToken);

        return results;
    }
}
