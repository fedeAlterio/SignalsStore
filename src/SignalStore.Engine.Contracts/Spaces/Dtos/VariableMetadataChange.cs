using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer]
public sealed record VariableMetadataChange(
    [property: Id(0)] VariablePath Path,
    [property: Id(1)] string Description,
    [property: Id(2)] IReadOnlyList<string> Tags);
