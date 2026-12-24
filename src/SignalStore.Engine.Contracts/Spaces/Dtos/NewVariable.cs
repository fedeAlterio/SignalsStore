using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer]
public sealed record NewVariable(
    [property: Id(0)] VariablePath Path,
    [property: Id(1)] VariableDefinition Definition,
    [property: Id(2)] string Description,
    [property: Id(3)] IReadOnlyList<string> Tags);
