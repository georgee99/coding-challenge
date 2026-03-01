using GateAnalytics.Application.Abstractions;
using GateAnalytics.Application.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GateAnalytics.Infrastructure.BackgroundServices;

/// <summary>
/// Background service that generates random sensor events and writes them to the event queue.
/// </summary>
public sealed class EventGeneratorHostedService : BackgroundService
{
    private readonly IEventQueue _eventQueue;
    private readonly ILogger<EventGeneratorHostedService> _logger;

    private static readonly string[] Gates = ["Gate A", "Gate B", "Gate C", "Gate D"]; // Up to four gates
    private static readonly string[] EventTypes = ["enter", "leave"];
    private const int MinDelayMilliseconds = 2000;
    private const int MaxDelayMilliseconds = 5000;
    private const int MinPeopleCount = 1;
    private const int MaxPeopleCount = 10; // can change this later tbh

    public EventGeneratorHostedService(
        IEventQueue eventQueue,
        ILogger<EventGeneratorHostedService> logger
    )
    {
        _eventQueue = eventQueue ?? throw new ArgumentNullException(nameof(eventQueue));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting Event Generator");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var sensorEvent = GenerateRandomEvent();

                await _eventQueue.WriteAsync(sensorEvent, stoppingToken);

                _logger.LogDebug(
                    "Generated event: Gate: {Gate} | Type: {Type} | People: {People}",
                    sensorEvent.Gate,
                    sensorEvent.Type,
                    sensorEvent.NumberOfPeople
                );

                // 2 to 5 second delay
                var delay = Random.Shared.Next(MinDelayMilliseconds, MaxDelayMilliseconds);
                await Task.Delay(delay, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Event Generator is stopping due to cancellation request.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event Generator encountered an unexpected error.");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping Event Generator");
        await base.StopAsync(cancellationToken);
        _logger.LogInformation("Event Generator stopped.");
    }

    private static SensorEvent GenerateRandomEvent()
    {
        return new SensorEvent
        {
            Id = Guid.NewGuid(),
            Gate = Gates[Random.Shared.Next(Gates.Length)],
            Type = EventTypes[Random.Shared.Next(EventTypes.Length)],
            TimestampUtc = DateTimeOffset.UtcNow,
            NumberOfPeople = Random.Shared.Next(MinPeopleCount, MaxPeopleCount + 1),
        };
    }
}
