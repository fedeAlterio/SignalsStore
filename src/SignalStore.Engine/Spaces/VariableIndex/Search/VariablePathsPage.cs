using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed record VariablePathsPage(int Total, ValueEqualList<VariablePath> Paths, FoundNamespaces Namespaces);
