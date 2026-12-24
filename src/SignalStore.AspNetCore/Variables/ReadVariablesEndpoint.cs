using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Variables;

public static class ReadVariablesEndpoint
{
    public static void MapReadVariablesEndpoint(this IEndpointRouteBuilder space)
    {
        space.MapGet("variables", Read);
        space.MapPost("variables/read", Read);
    }

    static async Task<IResult> Read(SpaceInTheRoute space, RequestedPaths requested, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var variables = await spaces.GetVariables(space.Id, requested.Paths);
        return SignalStoreJson.Answer(variables.ToVariablesJson());
    }
}
