namespace SignalStore.Engine.Spaces.Effects.Dtos;

public union PacingDeadline(NoPacingDeadline, PacingDeadlineAt);

[GenerateSerializer]
public sealed record NoPacingDeadline
{
    public static NoPacingDeadline Instance { get; } = new();
}

[GenerateSerializer]
public sealed record PacingDeadlineAt([property: Id(0)] DateTimeOffset Instant);
