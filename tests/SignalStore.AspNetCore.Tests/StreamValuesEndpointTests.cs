using System.Net;
using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class StreamValuesEndpointTests(SignalStoreApiForTests api)
{
    const string SpeedAndTemperature = """{"variables":[{"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"}}},{"path":"room1.temperature","definition":{"kind":"plain","type":{"kind":"float"}}}]}""";

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_stream_starts_with_every_value_then_sends_only_what_changes(bool pathsInTheBody)
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", SpeedAndTemperature);

        await using var stream = await OpenTheValues(space, pathsInTheBody, "room1.speed", "room1.temperature");
        var full = await stream.NextEvent();
        await api.Post($"{space}/values", """{"values":[{"path":"room1.speed","value":4}]}""");
        var changed = await stream.NextEvent();
        await api.Post($"{space}/variables/remove", """{"paths":["room1.temperature"]}""", HttpStatusCode.NoContent);
        var removed = await stream.NextEvent();

        Assert.Equal("full", full.EventType);
        Assert.Equal(["room1.speed", "room1.temperature"], PathsOf(full.Data["variables"]!));
        Assert.Equal("changed", changed.EventType);
        Assert.Equal(["room1.speed"], PathsOf(changed.Data["variables"]!));
        Assert.Equal(4, (double)changed.Data["variables"]![0]!["value"]!);
        JsonAssert.Equal("""["room1.temperature"]""", removed.Data["removed"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_silent_stream_sends_keep_alives_and_still_sends_the_next_change()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", SpeedAndTemperature);
        await using var stream = await OpenTheValues(space, pathsInTheBody: false, "room1.speed");
        await stream.NextEvent();

        var firstKeepAlive = await stream.NextEventWhileTheClockAdvances();
        var secondKeepAlive = await stream.NextEventWhileTheClockAdvances();
        await api.Post($"{space}/values", """{"values":[{"path":"room1.speed","value":4}]}""");
        var changed = await stream.NextEventOtherThanAKeepAlive();

        Assert.Equal("keepAlive", firstKeepAlive.EventType);
        Assert.Equal("keepAlive", secondKeepAlive.EventType);
        Assert.Equal("changed", changed.EventType);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"paths":[]}""")]
    [InlineData("""{"paths":["Not valid"]}""")]
    public async Task A_wrong_request_is_rejected_before_the_stream_starts(string body)
    {
        var space = await api.CreateASpace();

        await api.Post($"{space}/stream/values", body, HttpStatusCode.BadRequest);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Too_many_variables_are_rejected_before_the_stream_starts()
    {
        var space = await api.CreateASpace();

        await api.Post($"{space}/stream/values", $$"""{"paths":[{{string.Join(',', Enumerable.Range(0, 501).Select(static index => $"\"room1.v{index}\""))}}]}""", HttpStatusCode.BadRequest);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_stream_of_a_space_that_does_not_exist_answers_not_found() =>
        await api.Get("/api/spaces/nowhere/stream/values?paths=room1.speed", HttpStatusCode.NotFound);

    Task<OpenStream> OpenTheValues(string space, bool pathsInTheBody, params string[] paths) => pathsInTheBody
        ? OpenStream.Create(api, HttpMethod.Post, $"{space}/stream/values", $$"""{"paths":[{{string.Join(',', paths.Select(static path => $"\"{path}\""))}}]}""")
        : OpenStream.Create(api, HttpMethod.Get, $"{space}/stream/values?paths={string.Join(',', paths)}");

    static IEnumerable<string?> PathsOf(JsonNode variables) => variables.AsArray().Select(static variable => (string?)variable!["path"]);
}
