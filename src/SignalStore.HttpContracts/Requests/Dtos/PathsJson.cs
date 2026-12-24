using SignalStore.Contracts.Paths;

namespace SignalStore.HttpContracts.Requests.Dtos;

public sealed record PathsJson(IReadOnlyList<VariablePath> Paths);
