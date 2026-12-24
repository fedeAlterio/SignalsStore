using SignalStore.Contracts.Paths;

namespace SignalStore.HttpContracts.Search.Dtos;

public sealed record FoundNamespacesJson(int Total, IReadOnlyList<FoundNamespaceJson> Namespaces);

public sealed record FoundNamespaceJson(VariablePath Path, string Description, bool RunsOnItsOwnGrain);
