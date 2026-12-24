using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Variables.Definitions.Helpers;
using SignalStore.AspNetCore.Variables.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.AspNetCore.Variables;

public static class CheckVariablesEndpoint
{
    public static void MapCheckVariablesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("variables/check", Check);

    static async Task<IResult> Check(SpaceInTheRoute space, JsonBody<NewVariablesJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var variables = await spaces.ReadTheVariablesWithWhatTheirScriptsUse(space.Id, body.Content);
        var checkedVariables = await spaces.CheckVariablesWithoutAddingThem(space.Id, variables, body.Content.ConflictPolicy);
        return SignalStoreJson.Answer(checkedVariables.ToVariablesJson());
    }
}
