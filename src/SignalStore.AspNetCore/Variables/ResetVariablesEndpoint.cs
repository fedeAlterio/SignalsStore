using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Requests.Dtos;

namespace SignalStore.AspNetCore.Variables;

public static class ResetVariablesEndpoint
{
    public static void MapResetVariablesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("variables/reset", Reset);

    static async Task<IResult> Reset(SpaceInTheRoute space, JsonBody<PathsJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.ResetVariables(space.Id, body.Content.Paths);
        return TypedResults.NoContent();
    }
}
