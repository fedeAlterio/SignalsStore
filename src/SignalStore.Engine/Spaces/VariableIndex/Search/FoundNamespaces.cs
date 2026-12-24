using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed record FoundNamespaces(int Total, ValueEqualList<FoundNamespace> Namespaces);

public sealed record FoundNamespace(VariablePath Path, string Description, bool RunsOnItsOwnGrain);
