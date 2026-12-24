using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Values.Helpers;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.HttpContracts.Values.Dtos;

namespace SignalStore.AspNetCore.Values;

public static class WriteValuesEndpoint
{
    public static void MapWriteValuesEndpoint(this IEndpointRouteBuilder space) => space.MapPost("values", Write);

    static async Task<IResult> Write(SpaceInTheRoute space, JsonBody<ValueWritesJson> body, ValueWritesCreatingTheMissingVariables valueWrites, CancellationToken cancellationToken) =>
        SignalStoreJson.Answer(await valueWrites.WriteEachValue(space.Id, body.Content.Values));
}
