using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Tree;

[GenerateSerializer]
public sealed record TreeChildrenFrame([property: Id(0)] IReadOnlyList<StreamedTreeChild> Children);

public union StreamedTreeChild(NamespaceInTheTree, StreamedTreeVariable);

[GenerateSerializer]
public sealed record StreamedTreeVariable(
    [property: Id(0)] VariablePath Path,
    [property: Id(1)] VariableKindName Kind,
    [property: Id(2)] VariableValueType Type);
