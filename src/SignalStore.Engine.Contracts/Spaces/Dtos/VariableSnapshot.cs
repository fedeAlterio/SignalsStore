using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Metadata;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer]
public sealed record VariableSnapshot(
    [property: Id(0)] VariablePath Path,
    [property: Id(1)] VariableKindSnapshot Kind,
    [property: Id(2)] VariableMetadata Metadata,
    [property: Id(3)] VariableValue Value,
    [property: Id(4)] DateTimeOffset ValueChangedAt);
