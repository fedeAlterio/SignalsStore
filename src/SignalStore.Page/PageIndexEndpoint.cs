using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.Page.Files;

namespace SignalStore.Page;

internal static class PageIndexEndpoint
{
    public static void MapPageIndexEndpoint(this IEndpointRouteBuilder page, IReadOnlyList<PageFile> files)
    {
        var index = files.SingleOrDefault(static file => file.IsTheIndex);
        page.MapMethods("/", PageMethods.GetAndHead, (HttpContext http) => Show(http, index)).ExcludeFromDescription();
    }

    static IResult Show(HttpContext http, PageFile? index)
    {
        var requestedPath = $"{http.Request.PathBase}{http.Request.Path}";
        if (!requestedPath.EndsWith('/'))
        {
            return Results.LocalRedirect($"~{http.Request.Path}/{http.Request.QueryString}");
        }

        return index is null
            ? Results.Problem("The page is not in this build: run 'npm ci' and 'npm run build' in src/SignalStore.Web, then build again.", statusCode: StatusCodes.Status404NotFound)
            : new PageFileResult(index);
    }
}
