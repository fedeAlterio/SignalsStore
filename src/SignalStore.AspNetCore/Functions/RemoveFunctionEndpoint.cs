using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Functions.Helpers;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Functions;

public static class RemoveFunctionEndpoint
{
    public static void MapRemoveFunctionEndpoint(this IEndpointRouteBuilder space) => space.MapDelete("functions/{name}", Remove);

    static async Task<IResult> Remove(SpaceInTheRoute space, string name, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var result = await spaces.SpaceRoot(space.Id).RemoveFunction(FunctionName.ParseOrThrow(name));
        return SignalStoreJson.Answer(result.Warning.ToJson());
    }
}
