using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Spaces.Helpers;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.HttpContracts.Spaces.Dtos;

namespace SignalStore.AspNetCore.Spaces;

public static class CreateSpaceEndpoint
{
    public static void MapCreateSpaceEndpoint(this IEndpointRouteBuilder spaces) => spaces.MapPost("", Create);

    static async Task<IResult> Create(JsonBody<NewSpaceJson> body, SpaceCatalog catalog, CancellationToken cancellationToken)
    {
        var space = await catalog.Create(body.Content.Name, cancellationToken);
        return SignalStoreJson.Answer(space.ToJson(), StatusCodes.Status201Created);
    }
}
