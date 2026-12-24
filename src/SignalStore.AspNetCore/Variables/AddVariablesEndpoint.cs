using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Variables.Definitions.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Variables;

public static class AddVariablesEndpoint
{
    public static void MapAddVariablesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("variables", Add);

    static async Task<IResult> Add(SpaceInTheRoute space, JsonBody<NewVariablesJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var request = body.Content;
        var variables = await spaces.ReadTheVariablesWithWhatTheirScriptsUse(space.Id, request);
        var result = await spaces.AddVariables(space.Id, variables, request.ConflictPolicy);
        return SignalStoreJson.Answer(new AddedVariablesJson(result.Added, result.Replaced, result.SkippedBecauseTheyExist));
    }
}
