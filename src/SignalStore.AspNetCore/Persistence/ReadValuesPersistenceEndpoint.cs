using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Persistence.Helpers;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Persistence;

public static class ReadValuesPersistenceEndpoint
{
    public static void MapReadValuesPersistenceEndpoint(this IEndpointRouteBuilder space) => space.MapGet("persistence", Read);

    static async Task<IResult> Read(SpaceInTheRoute space, NamespaceInTheQuery query, ISignalStoreSpaces spaces, CancellationToken cancellationToken) =>
        SignalStoreJson.Answer((await spaces.GetValuesPersistenceOf(space.Id, query.Node)).ToJson());
}
