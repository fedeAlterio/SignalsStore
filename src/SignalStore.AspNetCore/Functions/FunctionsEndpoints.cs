using Microsoft.AspNetCore.Routing;

namespace SignalStore.AspNetCore.Functions;

public static class FunctionsEndpoints
{
    public static void MapFunctionsEndpoints(this IEndpointRouteBuilder space)
    {
        space.MapListFunctionsEndpoint();
        space.MapSetFunctionEndpoint();
        space.MapRemoveFunctionEndpoint();
    }
}
