using GateAnalytics.Application.Abstractions;
using GateAnalytics.Infrastructure.Persistence;
using GateAnalytics.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GateAnalytics.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that consumes sensor events from the queue and persists them to the database.
/// </summary>
public sealed class EventConsumerHostedService : BackgroundService
{
    private readonly IEventQueue _eventQueue;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<EventConsumerHostedService> _logger;

    public EventConsumerHostedService(
        IEventQueue eventQueue,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<EventConsumerHostedService> logger
    )
    {
        _eventQueue = eventQueue ?? throw new ArgumentNullException(nameof(eventQueue));
        _serviceScopeFactory =
            serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Event Consumer started. Now processing events from queue...");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await ConsumeAndPersistEventAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Event Consumer is stopping due to cancellation request.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event Consumer encountered an unexpected error.");
            throw;
        }
    }

    /// <summary>
    /// Cosnuming and sending events to the database. This method will read an event from the queue,
    /// create a new scope for the DbContext, and persist the event to the database.
    /// </summary>
    private async Task ConsumeAndPersistEventAsync(CancellationToken cancellationToken)
    {
        try
        {
            var sensorEvent = await _eventQueue.ReadAsync(cancellationToken);

            // The DBContext Scope means that we get a fresh instance of the DBContext for each event,
            // which is important for thread safety
            await using var scope = _serviceScopeFactory.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<GateAnalyticsDbContext>();

            var entity = new SensorEventEntity
            {
                Id = sensorEvent.Id,
                Gate = sensorEvent.Gate,
                Type = sensorEvent.Type,
                TimestampUtc = sensorEvent.TimestampUtc,
                NumberOfPeople = sensorEvent.NumberOfPeople,
            };

            // Persist to database
            await dbContext.SensorEvents.AddAsync(entity, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogDebug(
                "Persisted event: Gate: {Gate} | Type: {Type} | People: {People}",
                entity.Gate,
                entity.Type,
                entity.NumberOfPeople
            );
        }
        catch (OperationCanceledException)
        {
            // Cancellation
            throw;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("completed"))
        {
            _logger.LogInformation("Event queue has been completed. No more events to process.");
            throw new OperationCanceledException();
        }
        catch (DbUpdateException ex)
        {
            // Database error. Log without throwing so it continues
            _logger.LogError(ex, "Failed to persist sensor event to database. Event will be lost.");
        }
        catch (Exception ex)
        {
            // Unexpected error. Log without throwing
            _logger.LogError(ex, "Unexpected error while processing sensor event.");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Event Consumer is stopping.");
        await base.StopAsync(cancellationToken);
        _logger.LogInformation("Event Consumer stopped.");
    }
}
