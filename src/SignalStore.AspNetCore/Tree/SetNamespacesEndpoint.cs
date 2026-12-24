using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Tree.Dtos;

namespace SignalStore.AspNetCore.Tree;

public static class SetNamespacesEndpoint
{
    public static void MapSetNamespacesEndpoint(this IEndpointRouteBuilder space) => space.MapPut("namespaces", Set);

    static async Task<IResult> Set(SpaceInTheRoute space, JsonBody<NewNamespacesJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.SetNamespaces(space.Id, [.. body.Content.Namespaces.Select(static child => new NewNamespace(child.Path, child.Description))]);
        return TypedResults.NoContent();
    }
}
