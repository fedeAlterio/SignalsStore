using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Mcp.Variables;

public sealed record VariablesToSet<TDefinition>(IReadOnlyList<VariablePath> Paths, TDefinition Definition, string? Description, IReadOnlyList<string>? Tags)
    where TDefinition : VariableDefinitionJson
{
    public NewVariablesJson KeepingWhatIsLeftOutOf(IReadOnlyDictionary<VariablePath, VariableSnapshot> existing) => new(
        [
            .. Paths.Select(path =>
            {
                var metadata = existing.GetValueOrDefault(path)?.Metadata;
                return new NewVariableJson(path, Definition, Description ?? metadata?.Description ?? "", Tags ?? metadata?.Tags);
            })
        ],
        VariableConflictPolicy.Overwrite);
}
