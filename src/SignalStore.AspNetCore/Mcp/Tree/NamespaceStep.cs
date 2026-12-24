using SignalStore.Contracts.Paths;

namespace SignalStore.AspNetCore.Mcp.Tree;

public sealed record NamespaceStep(IReadOnlyList<VariablePath> ChangedPaths, Func<ValueTask> Run);
