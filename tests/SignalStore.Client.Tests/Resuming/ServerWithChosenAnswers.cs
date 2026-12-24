using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace SignalStore.Client.Tests.Resuming;

public sealed class ServerWithChosenAnswers(params Func<HttpResponseMessage>[] answers) : HttpMessageHandler
{
    readonly ConcurrentQueue<(Uri? Address, AuthenticationHeaderValue? Authorization)> _received = new();

    public int Requests => _received.Count;

    public IReadOnlyCollection<(Uri? Address, AuthenticationHeaderValue? Authorization)> Received => _received;

    public static Func<HttpResponseMessage> Refusing(HttpStatusCode statusCode) => () => new HttpResponseMessage(statusCode);

    public static Func<HttpResponseMessage> Unreachable { get; } = static () => throw new HttpRequestException("Connection refused.");

    public static Func<HttpResponseMessage> Answering(HttpStatusCode statusCode, string contentType, string body) =>
        () => new HttpResponseMessage(statusCode) { Content = new StringContent(body, Encoding.UTF8, contentType) };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _received.Enqueue((request.RequestUri, request.Headers.Authorization));
        return Task.FromResult(answers[_received.Count - 1]());
    }
}
