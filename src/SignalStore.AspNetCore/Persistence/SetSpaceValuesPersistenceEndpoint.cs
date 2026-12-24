using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Persistence.Helpers;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Persistence.Dtos;

namespace SignalStore.AspNetCore.Persistence;

public static class SetSpaceValuesPersistenceEndpoint
{
    public static void MapSetSpaceValuesPersistenceEndpoint(this IEndpointRouteBuilder space) => space.MapPut("persistence", Set);

    static async Task<IResult> Set(SpaceInTheRoute space, JsonBody<SpaceValuesPersistenceJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.SetValuesPersistenceOfTheSpace(space.Id, body.Content.Policy.ToPolicy());
        return TypedResults.NoContent();
    }
}
