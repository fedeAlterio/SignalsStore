using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Tree;

public static class TreeEndpoints
{
    public static void MapTreeEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapReadTreeChildrenEndpoint();
        space.MapSetNamespacesEndpoint();
        space.MapRemoveNamespacesEndpoint();
        space.MapMoveNamespaceToItsOwnGrainEndpoint();
        space.MapBringNamespaceBackToItsParentGrainEndpoint();
        space.MapLetEveryChildOfTheNamespaceRunOnItsOwnGrainEndpoint();
    }
}
