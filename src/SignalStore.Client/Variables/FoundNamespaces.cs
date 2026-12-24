using SignalStore.Contracts.Paths;

namespace SignalStore.Client.Variables;

public sealed record FoundNamespaces(int Total, IReadOnlyList<FoundNamespace> Namespaces);

public sealed record FoundNamespace(VariablePath Path, string Description, bool RunsOnItsOwnGrain);
