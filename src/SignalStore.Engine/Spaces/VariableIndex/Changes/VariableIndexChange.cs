using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.VariableIndex.Changes;

public union VariableIndexChange(EveryRowOfTheOwnerReplaced, SomeRowsOfTheOwnerChanged);

public sealed record EveryRowOfTheOwnerReplaced(IReadOnlyList<IndexedVariable> Variables, IReadOnlyList<IndexedNamespace> Namespaces);

public sealed record SomeRowsOfTheOwnerChanged(
    IReadOnlyList<IndexedVariable> WrittenVariables,
    IReadOnlyList<VariablePath> RemovedVariables,
    IReadOnlyList<IndexedNamespace> WrittenNamespaces,
    IReadOnlyList<VariablePath> RemovedNamespaces);
