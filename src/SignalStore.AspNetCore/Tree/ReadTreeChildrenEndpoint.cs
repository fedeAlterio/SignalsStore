using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Tree.Dtos;
using SignalStore.AspNetCore.Tree.Helpers;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Tree;

public static class ReadTreeChildrenEndpoint
{
    public static void MapReadTreeChildrenEndpoint(this IEndpointRouteBuilder space) => space.MapGet("tree", Read);

    static async Task<IResult> Read(SpaceInTheRoute space, NamespaceInTheQuery query, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var children = (await spaces.GetTreeChildren(space.Id, query.Node)).Select(static child => child.Value).ToList();
        return SignalStoreJson.Answer(new TreeChildrenJson(
            [.. children.OfType<NamespaceInTheTree>().Select(static child => child.ToJson())],
            [.. children.OfType<VariableSnapshot>().Select(static child => child.ToJson())]));
    }
}
