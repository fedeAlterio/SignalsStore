using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Spaces.Dtos;

[GenerateSerializer]
public sealed record SavedTemporalSlot(
    [property: Id(0)] string Key,
    [property: Id(1)] VariableValue Current,
    [property: Id(2)] VariableValue Previous,
    [property: Id(3)] DateTimeOffset ChangedAt);
