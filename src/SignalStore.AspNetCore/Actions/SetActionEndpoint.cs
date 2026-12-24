using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Actions.Helpers;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Actions;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Actions.Dtos;

namespace SignalStore.AspNetCore.Actions;

public static class SetActionEndpoint
{
    public static void MapSetActionEndpoint(this IEndpointRouteBuilder space) => space.MapPut("actions/{name}", Set);

    static async Task<IResult> Set(SpaceInTheRoute space, string name, JsonBody<ActionDefinitionJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var action = await spaces.ReadTheActionWithWhatItsScriptUses(space.Id, ActionName.ParseOrThrow(name), body.Content);
        await spaces.SpaceRoot(space.Id).SetAction(action);
        return TypedResults.NoContent();
    }
}
