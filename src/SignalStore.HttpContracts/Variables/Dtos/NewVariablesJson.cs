using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;

namespace SignalStore.HttpContracts.Variables.Dtos;

public sealed record NewVariablesJson(IReadOnlyList<NewVariableJson> Variables, VariableConflictPolicy ConflictPolicy = VariableConflictPolicy.Fail);

public sealed record NewVariableJson(VariablePath Path, VariableDefinitionJson Definition, string Description = "", IReadOnlyList<string>? Tags = null);

public sealed record AddedVariablesJson(IReadOnlyList<VariablePath> Added, IReadOnlyList<VariablePath> Replaced, IReadOnlyList<VariablePath> Skipped);
