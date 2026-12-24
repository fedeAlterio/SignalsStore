using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed record VariablesPage(int Total, IReadOnlyList<VariableSnapshot> Variables, FoundNamespaces Namespaces);
