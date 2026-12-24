using System.Net;
using System.Net.ServerSentEvents;
using SignalStore.Client.Requests.Helpers;

namespace SignalStore.Client.Streams.Helpers;

internal static class EventStreamResponseHelpers
{
    const string EventStream = "text/event-stream";

    public static bool MayBeAcceptedLater(this HttpResponseMessage response) =>
        response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError;

    public static bool IsALostConnection(this Exception exception, CancellationToken cancellationToken) =>
        !cancellationToken.IsCancellationRequested && exception is HttpRequestException or IOException or OperationCanceledException;

    public static async ValueTask<IAsyncEnumerator<SseItem<string>>> ReadTheEventsOrThrowTheRefusal(this HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw await response.ReadTheRejection(cancellationToken);
        }

        if (response.Content.Headers.ContentType?.MediaType is var mediaType && mediaType != EventStream)
        {
            throw new SignalStoreRequestException(response.StatusCode, $"The server answered {mediaType ?? "nothing"} instead of {EventStream}: check the address.");
        }

        var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return SseParser.Create(body).EnumerateAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
    }
}
