namespace GateAnalytics.Infrastructure.Persistence.Entities;

public sealed class SensorEventEntity
{
    public Guid Id { get; set; }

    public string Gate { get; set; } = default!;

    public string Type { get; set; } = default!;

    public DateTimeOffset TimestampUtc { get; set; }

    public int NumberOfPeople { get; set; }
}
