using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Streams;

public static class StreamsEndpoints
{
    public static void MapStreamsEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapStreamValuesEndpoint();
        space.MapStreamVariablesPageEndpoint();
        space.MapStreamTreeChildrenEndpoint();
        space.MapStreamTreeNodesEndpoint();
    }
}
