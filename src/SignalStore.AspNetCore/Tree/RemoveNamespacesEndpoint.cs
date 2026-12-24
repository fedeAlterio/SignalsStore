using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Requests.Dtos;

namespace SignalStore.AspNetCore.Tree;

public static class RemoveNamespacesEndpoint
{
    public static void MapRemoveNamespacesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("namespaces/remove", Remove);

    static async Task<IResult> Remove(SpaceInTheRoute space, JsonBody<PathsJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.RemoveNamespaces(space.Id, body.Content.Paths);
        return TypedResults.NoContent();
    }
}
