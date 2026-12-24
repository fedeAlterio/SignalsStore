using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SignalStore.AspNetCore.Access;
using SignalStore.AspNetCore.Actions;
using SignalStore.AspNetCore.Errors;
using SignalStore.AspNetCore.Functions;
using SignalStore.AspNetCore.Persistence;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Search;
using SignalStore.AspNetCore.Spaces;
using SignalStore.AspNetCore.Streams;
using SignalStore.AspNetCore.Tree;
using SignalStore.AspNetCore.Units;
using SignalStore.AspNetCore.Values;
using SignalStore.AspNetCore.Variables;

namespace SignalStore.AspNetCore;

public static class SignalStoreApiInstaller
{
    public static IServiceCollection AddSignalStoreApi(this IServiceCollection services, ApiAccess access) =>
        services
            .AddProblemDetails()
            .AddExceptionHandler<SignalStoreExceptionHandler>()
            .AddSingleton<ServerSentEventStreamOpener>()
            .AddSingleton<LiveTreeNodes>()
            .AddTheApiAccess(access);

    public static RouteGroupBuilder MapSignalStoreApi(this IEndpointRouteBuilder endpoints, string prefix = "/api")
    {
        var api = endpoints.MapGroup(prefix);
        api.RequireTheAccessToken(endpoints.ServiceProvider);
        api.MapListUnitsEndpoint();
        var spaces = api.MapGroup("spaces");
        spaces.MapSpacesEndpoints();
        var space = spaces.MapGroup($"{{{SpaceInTheRoute.RouteParameter}}}");
        space.MapVariablesEndpoints();
        space.MapSearchEndpoints();
        space.MapWriteValuesEndpoint();
        space.MapStreamsEndpoints();
        space.MapFunctionsEndpoints();
        space.MapActionsEndpoints();
        space.MapTreeEndpoints();
        space.MapValuesPersistenceEndpoints();
        return api;
    }
}
