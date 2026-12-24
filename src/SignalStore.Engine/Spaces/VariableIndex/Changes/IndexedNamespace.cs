using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.VariableIndex.Changes;

public sealed record IndexedNamespace(VariablePath Path, string Description, string SearchText);
