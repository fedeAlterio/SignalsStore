using SignalStore.Contracts.Paths;

namespace SignalStore.HttpContracts.Variables.Dtos;

public sealed record VariablesMetadataJson(IReadOnlyList<VariableMetadataJson> Variables);

public sealed record VariableMetadataJson(VariablePath Path, string Description, IReadOnlyList<string> Tags);
