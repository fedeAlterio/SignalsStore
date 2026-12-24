using SignalStore.Contracts.Search;

namespace SignalStore.Engine.Spaces.VariableIndex.Search;

public sealed record VariablesPageRequest(VariableFilter Filter, VariableOrder Order, PageRange Range);
