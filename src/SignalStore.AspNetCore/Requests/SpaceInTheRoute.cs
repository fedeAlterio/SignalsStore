using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Requests;

public sealed record SpaceInTheRoute(Guid Id) : IBindableFromHttpContext<SpaceInTheRoute>
{
    public const string RouteParameter = "space";

    public static async ValueTask<SpaceInTheRoute?> BindAsync(HttpContext http, ParameterInfo parameter)
    {
        var name = SpaceName.ParseOrThrow(http.GetRouteValue(RouteParameter)?.ToString() ?? "");
        var catalog = http.RequestServices.GetRequiredService<SpaceCatalog>();
        return new SpaceInTheRoute(await catalog.FindTheIdOrReject(name, http.RequestAborted));
    }
}
