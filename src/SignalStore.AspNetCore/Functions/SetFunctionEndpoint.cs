using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Functions.Helpers;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Functions;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Functions.Dtos;

namespace SignalStore.AspNetCore.Functions;

public static class SetFunctionEndpoint
{
    public static void MapSetFunctionEndpoint(this IEndpointRouteBuilder space) => space.MapPut("functions/{name}", Set);

    static async Task<IResult> Set(SpaceInTheRoute space, string name, JsonBody<FunctionDefinitionJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var function = body.Content.ToFunction(FunctionName.ParseOrThrow(name));
        var result = await spaces.SpaceRoot(space.Id).SetFunction(function);
        return SignalStoreJson.Answer(result.Warning.ToJson());
    }
}
