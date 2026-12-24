namespace SignalStore.Engine.Contracts.Spaces.Dtos;

public union MeasurementTime(MeasuredNow, MeasuredAt);

[GenerateSerializer, Immutable]
public sealed record MeasuredNow
{
    public static MeasuredNow Instance { get; } = new();
}

[GenerateSerializer, Immutable]
public sealed record MeasuredAt([property: Id(0)] DateTimeOffset Instant);
