namespace SignalStore.Engine.Spaces.Dtos;

[GenerateSerializer]
public sealed record EffectCreationsInTheCurrentMinute([property: Id(0)] DateTimeOffset MinuteStartedAt, [property: Id(1)] int Creations);
