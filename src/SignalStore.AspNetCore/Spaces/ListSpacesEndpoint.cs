using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Spaces.Helpers;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Spaces;

public static class ListSpacesEndpoint
{
    public static void MapListSpacesEndpoint(this IEndpointRouteBuilder spaces) => spaces.MapGet("", List);

    static async Task<IResult> List(SpaceCatalog catalog, CancellationToken cancellationToken)
    {
        var spaces = await catalog.ListInNameOrder(cancellationToken);
        return SignalStoreJson.Answer(spaces.ToJson());
    }
}
