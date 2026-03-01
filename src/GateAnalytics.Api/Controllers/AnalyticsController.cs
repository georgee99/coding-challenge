using GateAnalytics.Application.Analytics.Queries;
using GateAnalytics.Application.Analytics.Services;
using Microsoft.AspNetCore.Mvc;

namespace GateAnalytics.Api.Controllers;

/// <summary>
/// Controller for gate analytics operations.
/// </summary>
[ApiController]
[Route("[controller]")]
public sealed class AnalyticsController : ControllerBase
{
    private readonly IAnalyticsService _analyticsService;
    private readonly ILogger<AnalyticsController> _logger;

    private static readonly string[] ValidTypes = ["enter", "leave"];

    public AnalyticsController(
        IAnalyticsService analyticsService,
        ILogger<AnalyticsController> logger
    )
    {
        _analyticsService =
            analyticsService ?? throw new ArgumentNullException(nameof(analyticsService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Retrieves aggregated sensor event data grouped by gate and type.
    /// </summary>
    /// <returns>List of aggregated results grouped by gate and type.</returns>
    /// <response code="200">Returns the aggregated analytics data.</response>
    /// <response code="400">If validation fails (invalid time range or event type).</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAnalytics(
        [FromQuery] string? gate,
        [FromQuery] string? type,
        [FromQuery] DateTimeOffset? startTime,
        [FromQuery] DateTimeOffset? endTime,
        CancellationToken cancellationToken
    )
    {
        // Validate time range
        if (startTime.HasValue && endTime.HasValue && startTime.Value > endTime.Value)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid time range",
                detail: "startTime cannot be greater than endTime."
            );
        }

        // Validate event type
        if (!string.IsNullOrWhiteSpace(type))
        {
            var normalizedType = type.Trim().ToLowerInvariant();
            if (!ValidTypes.Contains(normalizedType))
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid event type",
                    detail: $"Type must be either 'enter' or 'leave'. Received: '{type}'."
                );
            }
        }

        var query = new GetAnalyticsQuery
        {
            Gate = gate,
            Type = type,
            StartTime = startTime,
            EndTime = endTime,
        };

        try
        {
            var results = await _analyticsService.GetAnalyticsAsync(query, cancellationToken);
            return Ok(results);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Analytics request was cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving analytics data.");
            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal server error",
                detail: "An error occurred while retrieving analytics data."
            );
        }
    }
}
