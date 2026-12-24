using System.IO.Pipelines;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace SignalStore.Client.Tests.Resuming;

public sealed class StreamWrittenByTheTest
{
    readonly Pipe _body = new();

    public HttpResponseMessage Answer() => new(HttpStatusCode.OK) { Content = new StreamContent(_body.Reader.AsStream()) { Headers = { ContentType = new MediaTypeHeaderValue("text/event-stream") } } };

    public async Task SendTheTemperature(double value) => await SendInPieces(EventWithTheTemperature(value), piece: int.MaxValue);

    public async Task SendInPieces(string text, int piece)
    {
        foreach (var bytes in Encoding.UTF8.GetBytes(text).Chunk(piece))
        {
            await _body.Writer.WriteAsync(bytes);
        }
    }

    public ValueTask End() => _body.Writer.CompleteAsync();

    public ValueTask Break() => _body.Writer.CompleteAsync(new IOException("The connection was reset."));

    public async Task<bool> WasLeftByTheClient() => (await _body.Writer.WriteAsync("\n"u8.ToArray())).IsCompleted;

    public static string EventWithTheTemperature(double value) =>
        FormattableString.Invariant($$"""event: full{{"\n"}}data: {"variables":[{"path":"room1.temperature","value":{{value}},"changedAt":"2026-01-01T00:00:00Z"}]}{{"\n\n"}}""");
}
