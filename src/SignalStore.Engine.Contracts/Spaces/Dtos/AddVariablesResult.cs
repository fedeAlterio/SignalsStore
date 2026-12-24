using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer]
public sealed record AddVariablesResult(
    [property: Id(0)] IReadOnlyList<VariablePath> Added,
    [property: Id(1)] IReadOnlyList<VariablePath> Replaced,
    [property: Id(2)] IReadOnlyList<VariablePath> SkippedBecauseTheyExist);
