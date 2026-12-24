using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.Engine.Spaces.VariableIndex.LivePages;

public union VariablesPageFrame(TotalOfTheSearch, NamespacesOfThePage, RowsOfThePage, ChangedRowsOfThePage);

public sealed record TotalOfTheSearch(int Total);

public sealed record NamespacesOfThePage(FoundNamespaces Found);

public sealed record RowsOfThePage(IReadOnlyList<VariableSnapshot> Variables);

public sealed record ChangedRowsOfThePage(IReadOnlyList<VariableSnapshot> ChangedValues, IReadOnlyList<VariableSnapshot> RedefinedVariables, IReadOnlyList<VariablePath> RemovedPaths);
