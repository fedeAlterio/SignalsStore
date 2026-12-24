using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Search.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.AspNetCore.Search;

public static class SearchVariablesEndpoint
{
    public static void MapSearchVariablesEndpoint(this IEndpointRouteBuilder space) => space.MapGet("variables/search", Search);

    static async Task<IResult> Search(SpaceInTheRoute space, [AsParameters] RequestedVariablesPage requested, VariableSearch search, CancellationToken cancellationToken)
    {
        var page = await search.FindThePage(space.Id, requested.ReadOrReject(), cancellationToken);
        return SignalStoreJson.Answer(page.ToJson());
    }
}
