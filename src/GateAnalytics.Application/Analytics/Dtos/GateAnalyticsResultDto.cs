namespace GateAnalytics.Application.Analytics.Dtos;

public sealed record GateAnalyticsResultDto
{
    public required string Gate { get; init; }
    public required string Type { get; init; }
    public int NumberOfPeople { get; init; }
}
