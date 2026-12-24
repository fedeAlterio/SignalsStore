using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Search;

public static class SearchEndpoints
{
    public static void MapSearchEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapSearchVariablesEndpoint();
        space.MapSearchTagsEndpoint();
    }
}
