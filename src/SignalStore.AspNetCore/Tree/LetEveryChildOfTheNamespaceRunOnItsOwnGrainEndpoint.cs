using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Tree;

public static class LetEveryChildOfTheNamespaceRunOnItsOwnGrainEndpoint
{
    public static void MapLetEveryChildOfTheNamespaceRunOnItsOwnGrainEndpoint(this IEndpointRouteBuilder space) => space.MapPost("namespaces/{path}/run-every-child-on-its-own-grain", LetEveryChildOfTheNamespaceRunOnItsOwnGrain);

    static async Task<IResult> LetEveryChildOfTheNamespaceRunOnItsOwnGrain(SpaceInTheRoute space, string path, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(space.Id, VariablePath.ParseOrThrow(path));
        return TypedResults.NoContent();
    }
}
