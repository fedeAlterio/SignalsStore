using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.Page.Files;

namespace SignalStore.Page;

internal static class PageFileEndpoint
{
    public static void MapPageFileEndpoint(this IEndpointRouteBuilder page, PageFile file) =>
        page.MapMethods(file.Path, PageMethods.GetAndHead, () => new PageFileResult(file)).ExcludeFromDescription();
}
