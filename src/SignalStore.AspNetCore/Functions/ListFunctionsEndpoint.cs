using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Functions.Helpers;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Functions.Dtos;

namespace SignalStore.AspNetCore.Functions;

public static class ListFunctionsEndpoint
{
    public static void MapListFunctionsEndpoint(this IEndpointRouteBuilder space) => space.MapGet("functions", List);

    static async Task<IResult> List(SpaceInTheRoute space, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var functions = await spaces.SpaceRoot(space.Id).GetFunctions();
        return SignalStoreJson.Answer(new FunctionsJson([.. functions.Select(static function => function.ToJson())]));
    }
}
