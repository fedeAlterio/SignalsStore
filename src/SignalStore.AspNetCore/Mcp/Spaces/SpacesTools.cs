using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Spaces.Helpers;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.HttpContracts.Spaces.Dtos;

namespace SignalStore.AspNetCore.Mcp.Spaces;

public sealed class SpacesTools(SpaceCatalog catalog)
{
    [McpServerTool(Name = "list_spaces", ReadOnly = true)]
    [Description("Lists the spaces of this SignalStore. A space is an isolated tree of variables with its own functions and actions; every other tool works inside one.")]
    public async Task<SpacesJson> ListSpaces(CancellationToken cancellationToken) =>
        (await catalog.ListInNameOrder(cancellationToken)).ToJson();

    [McpServerTool(Name = "create_space", Destructive = false)]
    [Description("Creates an empty space.")]
    public async Task<SpaceJson> CreateSpace(
        [Description("Lowercase letters, digits and '-', at most 63 characters. It cannot change later.")] SpaceName name,
        CancellationToken cancellationToken) =>
        (await catalog.Create(name, cancellationToken)).ToJson();

    [McpServerTool(Name = "delete_space", Destructive = true)]
    [Description("Permanently deletes a space with every variable, function and action inside it. Ask the user before calling it.")]
    public async Task<string> DeleteSpace([Description("The space to delete.")] SpaceName name, CancellationToken cancellationToken)
    {
        await catalog.Delete(name, cancellationToken);
        return $"Deleted the space '{name}'.";
    }
}
