using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Tree;

public static class BringNamespaceBackToItsParentGrainEndpoint
{
    public static void MapBringNamespaceBackToItsParentGrainEndpoint(this IEndpointRouteBuilder space) => space.MapPost("namespaces/{path}/bring-back-to-its-parent-grain", BringNamespaceBackToItsParentGrain);

    static async Task<IResult> BringNamespaceBackToItsParentGrain(SpaceInTheRoute space, string path, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.BringNamespaceBackToItsParentGrain(space.Id, VariablePath.ParseOrThrow(path));
        return TypedResults.NoContent();
    }
}
