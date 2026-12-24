using System.Net.ServerSentEvents;
using System.Text;
using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

public sealed class OpenStream(SignalStoreApiForTests api, HttpResponseMessage response, IAsyncEnumerator<SseItem<string>> events) : IAsyncDisposable
{
    public static async Task<OpenStream> Create(SignalStoreApiForTests api, HttpMethod method, string url, string? json = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json") };
        var response = await api.Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        return new OpenStream(api, response, SseParser.Create(await response.Content.ReadAsStreamAsync()).EnumerateAsync().GetAsyncEnumerator());
    }

    public async Task<(string EventType, JsonNode Data)> NextEvent()
    {
        Assert.True(await events.MoveNextAsync(), "The stream ended.");
        return (events.Current.EventType, JsonNode.Parse(events.Current.Data)!);
    }

    public async Task<(string EventType, JsonNode Data)> NextEventOtherThanAKeepAlive()
    {
        var next = await NextEvent();
        while (next.EventType == "keepAlive")
        {
            next = await NextEvent();
        }

        return next;
    }

    public async Task<(string EventType, JsonNode Data)> NextEventWhileTheClockAdvances()
    {
        var next = NextEvent();
        await api.AdvanceTheClockUntil(next);
        return await next;
    }

    public async Task<JsonNode> NextEventNamed(string eventType, Func<JsonNode, bool>? isTheAwaitedOne = null)
    {
        var (nextType, data) = await NextEventWhileTheClockAdvances();
        while (nextType != eventType || isTheAwaitedOne?.Invoke(data) == false)
        {
            (nextType, data) = await NextEventWhileTheClockAdvances();
        }

        return data;
    }

    public async Task ReadToTheEnd()
    {
        var end = ReadEveryEvent();
        await api.AdvanceTheClockUntil(end);
        await end;
    }

    public async ValueTask DisposeAsync()
    {
        response.Dispose();
        await events.DisposeAsync();
    }

    async Task ReadEveryEvent()
    {
        while (await events.MoveNextAsync())
        {
        }
    }
}
