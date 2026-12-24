using System.Text.Json.Serialization;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;

namespace SignalStore.AspNetCore.Variables.Dtos;

public sealed record VariableJson(
    VariablePath Path,
    VariableValue Value,
    DateTimeOffset ValueChangedAt,
    VariableDefinitionJson Definition,
    IReadOnlyList<VariablePath> Reads,
    IReadOnlyList<VariablePath> Writes,
    string Description,
    IReadOnlyList<string> Tags,
    DateTimeOffset CreatedAt,
    DateTimeOffset DefinitionChangedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CreatedByEffect,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Error);

public sealed record VariablesJson(IReadOnlyList<VariableJson> Variables);
