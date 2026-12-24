using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Actions.Helpers;
using SignalStore.AspNetCore.Mcp.Spaces.Helpers;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Actions.Dtos;

namespace SignalStore.AspNetCore.Mcp.Actions;

public sealed class ActionsTools(SpaceCatalog catalog, ISignalStoreSpaces spaces)
{
    const string NameDescription = "Name of the action.";

    [McpServerTool(Name = "list_actions", ReadOnly = true)]
    [Description("Lists the actions of a space with their script, parameters, reads, writes and guard.")]
    public async Task<ActionsJson> ListActions([Description(SpaceArgument.Description)] SpaceName space, CancellationToken cancellationToken)
    {
        var actions = await (await spaces.FindTheRootOrReject(catalog, space, cancellationToken)).GetActions();
        return new ActionsJson([.. actions.Select(static action => action.ToJson())]);
    }

    [McpServerTool(Name = "set_action", Destructive = true)]
    [Description("Creates or replaces an action: a named script that runs when it is invoked, checks its guard, then applies all its writes together or none, unless it saves some of them earlier with Platform.SaveChangesAsync(). Invocations run one after the other, so an action can read a value and change it safely, as long as it does not save in between: effects can change the value during a save. "
        + "Scripts are C#: call describe_script_language before writing the first one.")]
    public async Task<string> SetAction(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(NameDescription)] ActionName name,
        [Description("source: statements that assign plain variables at their full paths; the variables it reads and writes are found in the script. parameters: name and type of each argument, which the script reads by name. "
            + "guard: a condition that must be true, and the message for the caller when it is not. coalescing: latestInvocationPerCaller keeps only the newest invocation of each caller among those a program sends together over HTTP; it changes nothing for invoke_action.")] ActionDefinitionJson definition,
        CancellationToken cancellationToken)
    {
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        await spaces.SpaceRoot(spaceId).SetAction(await spaces.ReadTheActionWithWhatItsScriptUses(spaceId, name, definition));
        return $"Set the action '{name}'.";
    }

    [McpServerTool(Name = "remove_action", Destructive = true)]
    [Description("Removes an action.")]
    public async Task<string> RemoveAction([Description(SpaceArgument.Description)] SpaceName space, [Description(NameDescription)] ActionName name, CancellationToken cancellationToken)
    {
        await (await spaces.FindTheRootOrReject(catalog, space, cancellationToken)).RemoveAction(name);
        return $"Removed the action '{name}'.";
    }

    [McpServerTool(Name = "invoke_action")]
    [Description("Runs an action and answers with its outcome: applied with the paths that changed, rejected by its guard, failed with the error, or notFound. A failed action keeps the writes it saved with Platform.SaveChangesAsync() before failing.")]
    public async Task<ActionOutcomeJson> InvokeAction(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description(NameDescription)] ActionName name,
        CancellationToken cancellationToken,
        [Description("The value of each parameter by its name, such as {\"target\": 42}.")] IReadOnlyDictionary<string, JsonElement>? arguments = null)
    {
        var root = await spaces.FindTheRootOrReject(catalog, space, cancellationToken);
        var outcomes = await root.InvokeActions([new ActionInvocationJson(name, arguments).ToInvocation()]);
        return outcomes[0].ToJson();
    }
}
