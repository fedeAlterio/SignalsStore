using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using SignalStore.Page.Files;
using SignalStore.Page.Helpers;

namespace SignalStore.Page;

public static class SignalStorePageInstaller
{
    public static IEndpointConventionBuilder MapSignalStorePage(this IEndpointRouteBuilder endpoints, string prefix = "/", string apiPath = "/api") =>
        endpoints.MapSignalStorePage(prefix, apiPath, EmbeddedPageFileHelpers.ReadTheBuiltPage());

    internal static IEndpointConventionBuilder MapSignalStorePage(this IEndpointRouteBuilder endpoints, string prefix, string apiPath, IReadOnlyList<PageFile> files)
    {
        var page = endpoints.MapGroup(prefix.TrimEnd('/'));
        page.MapPageIndexEndpoint(files);
        page.MapPageSettingsEndpoint(PagePathHelpers.PathOfTheApiSeenFromThePage(prefix, apiPath));
        foreach (var file in files.Where(static file => !file.IsTheIndex && !file.HoldsTheSettings))
        {
            page.MapPageFileEndpoint(file);
        }

        return page;
    }
}
