using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Persistence;

public static class ValuesPersistenceEndpoints
{
    public static void MapValuesPersistenceEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapReadValuesPersistenceEndpoint();
        space.MapSetSpaceValuesPersistenceEndpoint();
        space.MapSetNamespaceValuesPersistenceEndpoint();
    }
}
