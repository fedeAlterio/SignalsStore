using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.Page.Files;

namespace SignalStore.Page;

internal static class PageSettingsEndpoint
{
    public static void MapPageSettingsEndpoint(this IEndpointRouteBuilder page, string apiPath) =>
        page.MapMethods(PageFile.SettingsPath, PageMethods.GetAndHead, (HttpResponse response) => Show(response, apiPath)).ExcludeFromDescription();

    static IResult Show(HttpResponse response, string apiPath)
    {
        response.Headers.CacheControl = PageFileCaching.AskAgainEveryTime;
        return Results.Json(new PageSettings(apiPath));
    }

    sealed record PageSettings(string ApiPath);
}
