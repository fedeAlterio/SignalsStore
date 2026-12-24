using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Actions;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Actions;

public static class RemoveActionEndpoint
{
    public static void MapRemoveActionEndpoint(this IEndpointRouteBuilder space) => space.MapDelete("actions/{name}", Remove);

    static async Task<IResult> Remove(SpaceInTheRoute space, string name, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.SpaceRoot(space.Id).RemoveAction(ActionName.ParseOrThrow(name));
        return TypedResults.NoContent();
    }
}
