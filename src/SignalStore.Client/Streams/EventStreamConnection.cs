using System.Net.ServerSentEvents;
using SignalStore.Client.Requests;
using SignalStore.Client.Streams.Helpers;

namespace SignalStore.Client.Streams;

internal sealed class EventStreamConnection : IAsyncDisposable
{
    readonly HttpResponseMessage _response;
    readonly IAsyncEnumerator<SseItem<string>> _events;
    readonly SilenceTimeout _silence;
    readonly CancellationToken _cancellationToken;

    EventStreamConnection(HttpResponseMessage response, IAsyncEnumerator<SseItem<string>> events, SilenceTimeout silence, CancellationToken cancellationToken)
    {
        _response = response;
        _events = events;
        _silence = silence;
        _cancellationToken = cancellationToken;
    }

    public static async ValueTask<EventStreamOpening> Open(ApiRequests api, HttpRequestMessage request, TimeSpan longestSilence, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var silence = new SilenceTimeout(longestSilence, timeProvider, cancellationToken);
        HttpResponseMessage? response = null;
        var isOpen = false;
        try
        {
            response = await api.OpenAStream(request, silence.Token);
            if (response.MayBeAcceptedLater())
            {
                return new LostConnection($"The server answered {(int)response.StatusCode}.");
            }

            var events = await response.ReadTheEventsOrThrowTheRefusal(silence.Token);
            isOpen = true;
            return new EventStreamConnection(response, events, silence, cancellationToken);
        }
        catch (Exception exception) when (exception.IsALostConnection(cancellationToken))
        {
            return new LostConnection(exception.Message);
        }
        finally
        {
            if (!isOpen)
            {
                response?.Dispose();
                silence.Dispose();
            }
        }
    }

    public async ValueTask<EventStreamReading> ReadTheNextEvent()
    {
        try
        {
            _silence.Start();
            if (!await _events.MoveNextAsync())
            {
                return new LostConnection("The server closed the stream.");
            }

            _silence.Stop();
            return _events.Current;
        }
        catch (Exception exception) when (exception.IsALostConnection(_cancellationToken))
        {
            return new LostConnection(exception.Message);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _events.DisposeAsync();
        _response.Dispose();
        _silence.Dispose();
    }
}
