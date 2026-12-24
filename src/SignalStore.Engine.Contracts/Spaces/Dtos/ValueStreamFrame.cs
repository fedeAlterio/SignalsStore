using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

public union ValueStreamFrame(FullValueStreamFrame, ChangedValuesFrame);

[GenerateSerializer]
public sealed record FullValueStreamFrame([property: Id(0)] IReadOnlyList<VariableSnapshot> Variables);

[GenerateSerializer]
public sealed record ChangedValuesFrame(
    [property: Id(0)] IReadOnlyList<VariableSnapshot> Changed,
    [property: Id(1)] IReadOnlyList<VariablePath> Removed);
