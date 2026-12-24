using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Persistence.Helpers;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Persistence.Dtos;

namespace SignalStore.AspNetCore.Persistence;

public static class SetNamespaceValuesPersistenceEndpoint
{
    public static void MapSetNamespaceValuesPersistenceEndpoint(this IEndpointRouteBuilder space) => space.MapPut("namespaces/{path}/persistence", Set);

    static async Task<IResult> Set(SpaceInTheRoute space, string path, JsonBody<NamespaceValuesPersistenceJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        await spaces.SetValuesPersistenceOfTheNamespace(space.Id, VariablePath.ParseOrThrow(path), body.Content.ToChoice());
        return TypedResults.NoContent();
    }
}
