using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Json;
using SignalStore.AspNetCore.Requests;
using SignalStore.Engine.Spaces.VariableIndex.Search;
using SignalStore.HttpContracts.Search.Dtos;

namespace SignalStore.AspNetCore.Search;

public static class SearchTagsEndpoint
{
    public static void MapSearchTagsEndpoint(this IEndpointRouteBuilder space) => space.MapGet("tags", Search);

    static async Task<IResult> Search(SpaceInTheRoute space, string? text, int? take, VariableSearch search, CancellationToken cancellationToken)
    {
        var range = PageRange.CreateOrReject(skip: 0, take ?? PageRange.DefaultTake);
        return SignalStoreJson.Answer(new TagsJson(await search.FindTheTags(space.Id, SearchedText.CreateOrReject(text ?? ""), range.Take, cancellationToken)));
    }
}
