using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Actions.Helpers;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Actions.Dtos;

namespace SignalStore.AspNetCore.Actions;

public static class InvokeActionsEndpoint
{
    public static void MapInvokeActionsEndpoint(this IEndpointRouteBuilder space) => space.MapPost("actions/invoke", Invoke);

    static async Task<IResult> Invoke(SpaceInTheRoute space, JsonBody<ActionInvocationsJson> body, ISignalStoreSpaces spaces, CancellationToken cancellationToken)
    {
        var outcomes = await spaces.SpaceRoot(space.Id).InvokeActions([.. body.Content.Invocations.Select(static invocation => invocation.ToInvocation())]);
        return SignalStoreJson.Answer(new ActionOutcomesJson([.. outcomes.Select(static outcome => outcome.ToJson())]));
    }
}
