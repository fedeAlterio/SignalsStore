using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Requests.Dtos;

namespace SignalStore.AspNetCore.Variables;

public static class RemoveVariablesEndpoint
{
    public static void MapRemoveVariablesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("variables/remove", Remove);

    static async Task<IResult> Remove(SpaceInTheRoute space, JsonBody<PathsJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.RemoveVariables(space.Id, body.Content.Paths);
        return TypedResults.NoContent();
    }
}
