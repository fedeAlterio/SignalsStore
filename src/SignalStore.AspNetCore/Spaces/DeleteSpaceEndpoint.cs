using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Spaces;

public static class DeleteSpaceEndpoint
{
    public static void MapDeleteSpaceEndpoint(this IEndpointRouteBuilder spaces) => spaces.MapDelete($"{{{SpaceInTheRoute.RouteParameter}}}", Delete);

    static async Task<IResult> Delete(string space, SpaceCatalog catalog, CancellationToken cancellationToken)
    {
        await catalog.Delete(SpaceName.ParseOrThrow(space), cancellationToken);
        return TypedResults.NoContent();
    }
}
