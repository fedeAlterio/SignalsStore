using SignalStore.Client.Values;
using SignalStore.Contracts.Paths;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;

namespace SignalStore.Client.Variables;

public sealed record Variable(
    VariablePath Path,
    ReceivedValue Value,
    DateTimeOffset ValueChangedAt,
    VariableDefinitionJson Definition,
    IReadOnlyList<VariablePath> Reads,
    IReadOnlyList<VariablePath> Writes,
    string Description,
    IReadOnlyList<string> Tags,
    DateTimeOffset CreatedAt,
    DateTimeOffset DefinitionChangedAt,
    string? CreatedByEffect = null,
    string? Error = null);

internal sealed record VariableList(IReadOnlyList<Variable> Variables);

public sealed record VariablesPage(int Total, IReadOnlyList<Variable> Variables, FoundNamespaces Namespaces);
