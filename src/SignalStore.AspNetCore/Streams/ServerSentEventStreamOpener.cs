using System.Net.ServerSentEvents;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalStore.AspNetCore.Streams.Dtos;
using SignalStore.AspNetCore.Tools.Helpers;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Tools.Helpers;
using SignalStore.HttpContracts.Streams;

namespace SignalStore.AspNetCore.Streams;

public sealed class ServerSentEventStreamOpener(IOptions<ServerSentEventStreamOptions> options, TimeProvider timeProvider, IHostApplicationLifetime server, CachedSpaceIds cachedSpaceIds, ILogger<ServerSentEventStream> logger)
{
    static readonly SseItem<object> KeepAlive = new(KeepAliveJson.Instance, ServerSentEventNames.KeepAlive);

    public async ValueTask<IResult> OpenOrRejectTheRequest<TFrame>(HttpContext http, Func<CancellationToken, IAsyncEnumerable<TFrame>> openTheFrames, Func<TFrame, SseItem<object>> toServerSentEvent, CancellationToken cancellationToken)
    {
        var clientLeftOrServerStops = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, server.ApplicationStopping);
        http.Response.RegisterForDispose(clientLeftOrServerStops);
        var events = await openTheFrames(clientLeftOrServerStops.Token)
            .Select(toServerSentEvent)
            .WithAKeepAliveAtEverySilenceOf(options.Value.SilenceBeforeAKeepAlive, KeepAlive, timeProvider)
            .WaitForTheFirstItem(clientLeftOrServerStops.Token);
        return new ServerSentEventStream(events, cachedSpaceIds, logger, clientLeftOrServerStops.Token);
    }
}
