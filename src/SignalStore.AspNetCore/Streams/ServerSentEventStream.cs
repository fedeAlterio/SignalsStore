using System.Buffers;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using SignalStore.AspNetCore.Errors.Helpers;
using SignalStore.AspNetCore.Json;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.Catalog;

namespace SignalStore.AspNetCore.Streams;

public sealed class ServerSentEventStream(IAsyncEnumerable<SseItem<object>> events, CachedSpaceIds cachedSpaceIds, ILogger<ServerSentEventStream> logger, CancellationToken clientLeftOrServerStops) : IResult
{
    public async Task ExecuteAsync(HttpContext http)
    {
        http.Response.ContentType = "text/event-stream";
        http.Response.Headers.CacheControl = "no-cache,no-store";
        http.Response.Headers["X-Accel-Buffering"] = "no";
        http.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();
        try
        {
            await SseFormatter.WriteAsync(events, http.Response.Body, WriteTheData, clientLeftOrServerStops);
        }
        catch (OperationCanceledException ended) when (clientLeftOrServerStops.IsCancellationRequested)
        {
            logger.LogDebug(ended, "A stream ended: its client left or the server is stopping.");
        }
        catch (Exception gone) when (gone is SpaceDeletedException or PathOwnedByAnotherPartitionException or SignalStoreValidationException)
        {
            cachedSpaceIds.ForgetTheSpacesIfOneWasDeleted(gone);
            logger.LogInformation(gone, "A stream ended: what it followed was deleted or moved. Its client finds out by connecting again.");
        }
    }

    static void WriteTheData(SseItem<object> item, IBufferWriter<byte> destination)
    {
        using var writer = new Utf8JsonWriter(destination);
        JsonSerializer.Serialize(writer, item.Data, item.Data.GetType(), SignalStoreJson.Options);
    }
}
