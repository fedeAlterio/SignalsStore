using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Tree;

[GenerateSerializer]
public sealed record NewNamespace([property: Id(0)] VariablePath Path, [property: Id(1)] string? Description);
