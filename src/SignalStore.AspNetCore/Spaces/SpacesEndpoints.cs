using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Spaces;

public static class SpacesEndpoints
{
    public static void MapSpacesEndpoints(this IEndpointRouteBuilder spaces)
    {
        spaces.MapCreateSpaceEndpoint();
        spaces.MapListSpacesEndpoint();
        spaces.MapDeleteSpaceEndpoint();
    }
}
