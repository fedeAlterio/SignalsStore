using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.VariableIndex.Changes;

public sealed record IndexedVariable(VariablePath Path, string TypeName, VariableKindName Kind, string SearchText, IReadOnlyList<string> Tags, DateTimeOffset CreatedAt);
