using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Actions.Helpers;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Actions.Dtos;

namespace SignalStore.AspNetCore.Actions;

public static class ListActionsEndpoint
{
    public static void MapListActionsEndpoint(this IEndpointRouteBuilder space) => space.MapGet("actions", List);

    static async Task<IResult> List(SpaceInTheRoute space, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var actions = await spaces.SpaceRoot(space.Id).GetActions();
        return SignalStoreJson.Answer(new ActionsJson([.. actions.Select(static action => action.ToJson())]));
    }
}
