using SignalStore.Client.Variables;
using SignalStore.Contracts.Paths;

namespace SignalStore.Client.Streams;

public union LiveVariablesPageEvent(TotalOfTheSearch, FoundNamespaces, RowsOfThePage, ChangedRowsOfThePage);

public sealed record TotalOfTheSearch(int Total);

public sealed record RowsOfThePage(IReadOnlyList<Variable> Variables);

public sealed record ChangedRowsOfThePage(IReadOnlyList<LiveValue> Variables, IReadOnlyList<Variable> Redefined, IReadOnlyList<VariablePath> Removed);
