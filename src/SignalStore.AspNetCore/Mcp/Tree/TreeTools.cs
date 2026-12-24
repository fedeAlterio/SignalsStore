using System.ComponentModel;
using ModelContextProtocol.Server;
using SignalStore.AspNetCore.Mcp.Ranges.Helpers;
using SignalStore.AspNetCore.Mcp.Tree.Dtos;
using SignalStore.AspNetCore.Mcp.Tree.Helpers;
using SignalStore.AspNetCore.Persistence.Helpers;
using SignalStore.AspNetCore.Tree.Helpers;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Tree.Helpers;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.HttpContracts.Persistence.Dtos;

namespace SignalStore.AspNetCore.Mcp.Tree;

public sealed class TreeTools(SpaceCatalog catalog, ISignalStoreSpaces spaces, SpacePartitionDirectory directory)
{
    const int DefaultChildrenInAPage = 200;
    const string OwnGrainAdvice =
        "A namespace can run on its own grain, so that its variables and scripts scale apart from the rest of the space. It must be moved there while it is empty; scripts can still use variables of other grains. ";

    const string PersistencePolicies =
        "onEveryChange loses nothing and writes the most; everyInterval saves the changes together; onlyOnDeactivation saves only when the grain stops, so an abrupt stop loses the values. "
        + "Definitions are always saved at once.";

    [McpServerTool(Name = "get_tree", ReadOnly = true)]
    [Description("Reads one level of the tree: the child namespaces and variables of a namespace, whether it runs on its own grain, and how often its values are saved.")]
    public async Task<TreePageJson> GetTree(
        [Description(SpaceArgument.Description)] SpaceName space,
        CancellationToken cancellationToken,
        [Description("Path of the namespace; omit it for the root of the space.")] VariablePath? @namespace = null,
        [Description("How many children to skip.")] int skip = 0,
        [Description("How many children to return, at most 500; namespaces come first.")] int take = DefaultChildrenInAPage)
    {
        var range = PageRange.CreateOrReject(skip, take);
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        var node = @namespace.ToTreeParent();
        var children = await spaces.GetTreeChildren(spaceId, node);
        var persistence = await spaces.GetValuesPersistenceOf(spaceId, node);
        var owner = await directory.FindThePartitionOwningTheChildrenOf(spaceId, node);
        var page = children.PageWithTheNamespacesFirst(range);
        return new TreePageJson(
            owner.IsTheGrainOf(@namespace),
            persistence.ToJson(),
            children.Count,
            [.. page.OfType<NamespaceInTheTree>().Select(static child => child.ToJson())],
            [.. page.OfType<VariableSnapshot>().Select(static child => child.ToJson())]);
    }

    [McpServerTool(Name = "set_namespaces", Destructive = true)]
    [Description("Creates namespaces or changes their description (left out, it stays as it is), parents before children whatever the order. " + OwnGrainAdvice
        + "Leaving out runsOnItsOwnGrain changes nothing for a namespace that already runs there: move_namespaces brings it back.")]
    public async Task<string> SetNamespaces(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Each namespace has a path (ranges such as floor{1..4}.room{1..5} expand), an optional description, runsOnItsOwnGrain to move it on its own grain, "
            + "and everyChildRunsOnItsOwnGrain to give a grain of its own to each child created from now on.")] IReadOnlyList<NamespaceToSetJson> namespaces,
        CancellationToken cancellationToken)
    {
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        var expanded = namespaces.ExpandTheRangesOrReject(static entry => entry.Path, nameof(namespaces));
        expanded.Select(static entry => entry.Path).RejectAPathNamedTwice();
        var entriesByPath = expanded.ToDictionary(static entry => entry.Path, static entry => entry.Entry);
        await entriesByPath.Keys.ParentsFirst()
            .GroupBy(static path => path.Segments.Count)
            .SelectMany(sameDepth => StepsToSetTheNamespacesOfOneDepth(spaceId, [.. sameDepth], entriesByPath))
            .ToList()
            .RunInOrderTellingWhereItStops(cancellationToken);
        return $"Set {entriesByPath.Count} namespaces.";
    }

    [McpServerTool(Name = "move_namespaces", Destructive = false)]
    [Description("Moves namespaces to their own grain, or back to the grain of their parent; they must be empty both ways, so a namespace and its child cannot move in one call. " + OwnGrainAdvice)]
    public async Task<string> MoveNamespaces(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Paths of the namespaces.")] IReadOnlyList<VariablePath> paths,
        [Description("ownGrain, or parentGrain.")] NamespaceDestination destination,
        CancellationToken cancellationToken)
    {
        var spaceId = await catalog.FindTheIdOrReject(space, cancellationToken);
        if (destination == NamespaceDestination.OwnGrain)
        {
            await paths.ParentsFirst().RunInOrderTellingWhereItStops(path => spaces.MoveNamespaceToItsOwnGrain(spaceId, path), cancellationToken);
        }
        else
        {
            await paths.ChildrenFirst().RunInOrderTellingWhereItStops(path => spaces.BringNamespaceBackToItsParentGrain(spaceId, path), cancellationToken);
        }

        return $"Moved {paths.Count} namespaces.";
    }

    [McpServerTool(Name = "remove_namespaces", Destructive = true)]
    [Description("Permanently removes namespaces with every variable and namespace inside them. Rejected when a script or an action that stays still uses one of the variables.")]
    public async Task<string> RemoveNamespaces(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("Paths of the namespaces.")] IReadOnlyList<VariablePath> paths,
        CancellationToken cancellationToken)
    {
        await spaces.RemoveNamespaces(await catalog.FindTheIdOrReject(space, cancellationToken), paths);
        return $"Removed {paths.Count} namespaces.";
    }

    [McpServerTool(Name = "set_space_values_persistence", Destructive = true)]
    [Description("Chooses the default of a space: when values are saved to the database. " + PersistencePolicies)]
    public async Task<string> SetSpaceValuesPersistence(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("The policy.")] ValuesPersistencePolicyJson policy,
        CancellationToken cancellationToken)
    {
        await spaces.SetValuesPersistenceOfTheSpace(await catalog.FindTheIdOrReject(space, cancellationToken), policy.ToPolicy());
        return "Changed the default of the space.";
    }

    [McpServerTool(Name = "set_namespace_values_persistence", Destructive = true)]
    [Description("Chooses when the values of a namespace that runs on its own grain are saved to the database. " + PersistencePolicies)]
    public async Task<string> SetNamespaceValuesPersistence(
        [Description(SpaceArgument.Description)] SpaceName space,
        [Description("A namespace that runs on its own grain.")] VariablePath @namespace,
        CancellationToken cancellationToken,
        [Description("The policy; omit it to follow the grain above again, up to the default of the space.")] ValuesPersistencePolicyJson? policy = null)
    {
        await spaces.SetValuesPersistenceOfTheNamespace(await catalog.FindTheIdOrReject(space, cancellationToken), @namespace, new NamespaceValuesPersistenceJson(policy).ToChoice());
        return policy is null
            ? $"The values of '{@namespace}' follow the grain above again."
            : $"The values of '{@namespace}' follow their own policy.";
    }

    IEnumerable<NamespaceStep> StepsToSetTheNamespacesOfOneDepth(Guid spaceId, IReadOnlyList<VariablePath> paths, IReadOnlyDictionary<VariablePath, NamespaceToSetJson> entriesByPath) =>
    [
        new NamespaceStep(paths, () => spaces.SetNamespaces(spaceId, [.. paths.Select(path => new NewNamespace(path, entriesByPath[path].Description))])),
        .. paths
            .Where(path => entriesByPath[path] is { RunsOnItsOwnGrain: true } or { EveryChildRunsOnItsOwnGrain: true })
            .Select(path => new NamespaceStep([path], () => ChooseTheGrainsOf(spaceId, path, entriesByPath[path])))
    ];

    async ValueTask ChooseTheGrainsOf(Guid spaceId, VariablePath path, NamespaceToSetJson entry)
    {
        if (entry.RunsOnItsOwnGrain)
        {
            await spaces.MoveNamespaceToItsOwnGrain(spaceId, path);
        }

        if (entry.EveryChildRunsOnItsOwnGrain)
        {
            await spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(spaceId, path);
        }
    }
}
