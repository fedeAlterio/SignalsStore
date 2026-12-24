using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Mcp.Ranges.Helpers;
using SignalStore.AspNetCore.Mcp.Variables.Dtos;
using SignalStore.AspNetCore.Values.Helpers;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.AspNetCore.Mcp.Variables;

public sealed class ChangeVariablesTools(SpaceCatalog catalog, ISignalStoreSpaces spaces, ValueWritesCreatingTheMissingVariables valueWrites)
{
    [McpServerTool(Name = "write_values", Destructive = true)]
    [Description("Writes values of plain variables. Each write has its own outcome: written, ignoredAsOlder or rejected with the reason; one that is rejected does not stop the others.")]
    public async Task<WriteOutcomesJson> WriteValues(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(VariableArgumentDescriptions.ValueWrites)] IReadOnlyList<ValueWriteJson> values,
        CancellationToken cancellationToken) =>
        await valueWrites.WriteEachValue(await catalog.FindTheIdOrReject(space, cancellationToken), values);

    [McpServerTool(Name = "reset_variables", Destructive = true)]
    [Description("Gives plain variables their start value again.")]
    public async Task<string> ResetVariables(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Exact paths.")] IReadOnlyList<VariablePath> paths,
        CancellationToken cancellationToken)
    {
        await spaces.ResetVariables(await catalog.FindTheIdOrReject(space, cancellationToken), paths);
        return $"Reset {paths.Count} variables.";
    }

    [McpServerTool(Name = "change_variable_metadata", Destructive = true)]
    [Description("Changes the description and the tags of variables of any kind. Values change with write_values, scripts with the set_ tools.")]
    public async Task<string> ChangeVariableMetadata(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Each change has a path and a description, tags or both; what is left out stays as it is.")] IReadOnlyList<MetadataChangeJson> changes,
        CancellationToken cancellationToken)
    {
        changes.Select(static change => change.Path).RejectAPathNamedTwice();
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        var existing = (await spaces.GetVariables(spaceId, [.. changes.Select(static change => change.Path)])).ToDictionary(static variable => variable.Path);
        await spaces.ChangeMetadata(spaceId, [.. changes.Select(change => KeepWhatIsLeftOutOrReject(change, existing))]);
        return $"Changed {changes.Count} variables.";
    }

    [McpServerTool(Name = "remove_variables", Destructive = true)]
    [Description("Permanently removes variables of any kind. Rejected when a script or an action that stays still uses one of them. When they are on several grains, a rejection by one does not undo what the others removed.")]
    public async Task<string> RemoveVariables(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Exact paths.")] IReadOnlyList<VariablePath> paths,
        CancellationToken cancellationToken)
    {
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        IReadOnlyList<VariablePath> distinctPaths = [.. paths.Distinct()];
        var existing = (await spaces.GetVariables(spaceId, distinctPaths)).Select(static variable => variable.Path).ToHashSet();
        await spaces.RemoveVariables(spaceId, [.. distinctPaths.Where(existing.Contains)]);
        return DescribeTheRemoval(existing.Count, [.. distinctPaths.Where(path => !existing.Contains(path))]);
    }

    static VariableMetadataChange KeepWhatIsLeftOutOrReject(MetadataChangeJson change, IReadOnlyDictionary<VariablePath, VariableSnapshot> existing) =>
        existing.TryGetValue(change.Path, out var variable)
            ? new VariableMetadataChange(change.Path, change.Description ?? variable.Metadata.Description, change.Tags ?? variable.Metadata.Tags)
            : throw new SignalStoreValidationException($"There is no variable at '{change.Path}'.");

    static string DescribeTheRemoval(int removed, IReadOnlyList<VariablePath> missing) => missing.Count == 0
        ? $"Removed {removed} variables."
        : $"Removed {removed} variables. There was none at {string.Join(", ", missing.Select(static path => $"'{path}'"))}.";
}
