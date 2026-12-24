using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Search;
using SignalStore.AspNetCore.Search.Helpers;
using SignalStore.AspNetCore.Streams.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.LivePages;

namespace SignalStore.AspNetCore.Streams;

public static class StreamVariablesPageEndpoint
{
    public static void MapStreamVariablesPageEndpoint(this IEndpointRouteBuilder space) => space.MapGet("stream/variables", Stream);

    static async Task<IResult> Stream(SpaceInTheRoute space, [AsParameters] RequestedVariablesPage requested, HttpContext http, LiveVariablesPages pages, ServerSentEventStreamOpener streams, CancellationToken cancellationToken)
    {
        var request = requested.ReadOrReject();
        return await streams.OpenOrRejectTheRequest(http, _ => pages.Stream(space.Id, request), static frame => frame.ToServerSentEvent(), cancellationToken);
    }
}
