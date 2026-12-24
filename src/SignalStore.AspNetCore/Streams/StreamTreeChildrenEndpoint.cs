using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SignalStore.AspNetCore.Requests;
using SignalStore.AspNetCore.Streams.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Streams;

public static class StreamTreeChildrenEndpoint
{
    public static void MapStreamTreeChildrenEndpoint(this IEndpointRouteBuilder space) => space.MapGet("stream/tree", Stream);

    static async Task<IResult> Stream(SpaceInTheRoute space, NamespaceInTheQuery query, HttpContext http, ISignalStoreSpaces spaces, ServerSentEventStreamOpener streams, CancellationToken cancellationToken) =>
        await streams.OpenOrRejectTheRequest(http, streamEnds => spaces.StreamTreeChildren(space.Id, query.Node, streamEnds), static frame => frame.ToServerSentEvent(), cancellationToken);
}
