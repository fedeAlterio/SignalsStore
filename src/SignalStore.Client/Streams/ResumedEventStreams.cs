using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using SignalStore.Client.Requests;
using SignalStore.HttpContracts.Streams;

namespace SignalStore.Client.Streams;

internal sealed partial class ResumedEventStreams(ApiRequests api, EventStreamReconnectionOptions options, TimeProvider timeProvider, ILogger logger)
{
    public async IAsyncEnumerable<TEvent> FollowAsync<TEvent>(Func<HttpRequestMessage> createTheRequest, Func<SseItem<string>, TEvent> read, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var wait = new GrowingReconnectionWait(options, timeProvider);
        while (true)
        {
            await foreach (var received in ReadUntilTheConnectionIsLostAsync(createTheRequest, cancellationToken))
            {
                wait.RestartFromTheShortestWait();
                if (received.EventType != ServerSentEventNames.KeepAlive)
                {
                    yield return read(received);
                }
            }

            await wait.WaitAndDoubleTheNextWait(cancellationToken);
        }
    }

    async IAsyncEnumerable<SseItem<string>> ReadUntilTheConnectionIsLostAsync(Func<HttpRequestMessage> createTheRequest, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var request = createTheRequest();
        var opening = await EventStreamConnection.Open(api, request, options.LongestSilence, timeProvider, cancellationToken);
        if (opening is LostConnection refused)
        {
            LogTheLostConnection(request.RequestUri, refused.Reason);
        }

        if (opening is not EventStreamConnection opened)
        {
            yield break;
        }

        await using var connection = opened;
        var reading = await connection.ReadTheNextEvent();
        while (reading is SseItem<string> received)
        {
            yield return received;
            reading = await connection.ReadTheNextEvent();
        }

        if (reading is LostConnection lost)
        {
            LogTheLostConnection(request.RequestUri, lost.Reason);
        }
    }

    [LoggerMessage(LogLevel.Warning, "The stream {Address} lost its connection and will be opened again: {Reason}")]
    partial void LogTheLostConnection(Uri? address, string reason);
}
