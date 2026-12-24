using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.HttpContracts.Streams.Dtos;

public sealed record StreamedTreeChildrenJson(IReadOnlyList<NamespaceJson> Namespaces, IReadOnlyList<StreamedTreeVariableJson> Variables);

public sealed record StreamedTreeVariableJson(VariablePath Path, VariableKindName Kind, VariableValueType Type);
