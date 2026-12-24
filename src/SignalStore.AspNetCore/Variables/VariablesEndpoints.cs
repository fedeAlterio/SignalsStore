using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Variables;

public static class VariablesEndpoints
{
    public static void MapVariablesEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapAddVariablesEndpoint();
        space.MapCheckVariablesEndpoint();
        space.MapReadVariablesEndpoint();
        space.MapRemoveVariablesEndpoint();
        space.MapResetVariablesEndpoint();
        space.MapChangeMetadataEndpoint();
    }
}
