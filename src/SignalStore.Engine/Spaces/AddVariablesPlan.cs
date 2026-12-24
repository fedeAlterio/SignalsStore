using SignalStore.Engine.Contracts.Spaces.Dtos;

namespace SignalStore.Engine.Spaces;

public sealed record AddVariablesPlan(
    IReadOnlyList<NewVariable> VariablesToAdd,
    IReadOnlyList<NewVariable> VariablesToReplace,
    IReadOnlyList<NewVariable> VariablesSkippedBecauseTheyExist);
