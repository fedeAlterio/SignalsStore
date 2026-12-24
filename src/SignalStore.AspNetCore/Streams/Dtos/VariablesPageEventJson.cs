using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.Contracts.Paths;

namespace SignalStore.AspNetCore.Streams.Dtos;

public sealed record VariablesPageTotalJson(int Total);

public sealed record VariablesPageRowsJson(IReadOnlyList<VariableJson> Variables);

public sealed record VariablesPageChangedRowsJson(IReadOnlyList<StreamedValueJson> Variables, IReadOnlyList<VariableJson> Redefined, IReadOnlyList<VariablePath> Removed);
