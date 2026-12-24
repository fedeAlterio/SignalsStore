using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Actions;

public static class ActionsEndpoints
{
    public static void MapActionsEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapListActionsEndpoint();
        space.MapSetActionEndpoint();
        space.MapRemoveActionEndpoint();
        space.MapInvokeActionsEndpoint();
    }
}
