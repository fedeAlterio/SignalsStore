using System.Text.Json;
using SignalStore.AspNetCore.Variables.Dtos;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Search.Dtos;

namespace SignalStore.AspNetCore.Mcp.Variables.Dtos;

public sealed record PlainVariableToAddJson(
    string Path,
    VariableValueType Type,
    VariableSemantics? Semantics = null,
    string Description = "",
    IReadOnlyList<string>? Tags = null)
{
    public JsonElement StartValue { get; init; }
}

public sealed record MetadataChangeJson(VariablePath Path, string? Description = null, IReadOnlyList<string>? Tags = null);

public sealed record DefinedVariablesJson(string Outcome, IReadOnlyList<VariableJson> FirstVariables);

public sealed record VariableNamesJson(int Total, IReadOnlyList<VariablePath> Paths, FoundNamespacesJson Namespaces);
