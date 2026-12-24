using System.Net;
using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class StreamVariablesPageEndpointTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_live_page_starts_with_the_total_and_the_whole_rows_in_order()
    {
        var space = await SpaceWith("room1.b", "room1.a", "room1.c");

        await using var stream = await OpenThePage(space, "order=path&take=2");
        var (total, page) = await FirstTotalAndPage(stream);

        Assert.Equal(3, (int)total["total"]!);
        Assert.Equal("room1.a,room1.b", PathsOf(page));
        Assert.Equal("plain", (string?)page["variables"]![0]!["definition"]!["kind"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_new_value_sends_only_the_value()
    {
        var space = await SpaceWith("room1.a", "room1.b");
        await using var stream = await OpenThePage(space, "order=path");
        await FirstTotalAndPage(stream);

        await Write(space, "room1.b", 4);
        var changed = await stream.NextEventNamed("changed");

        Assert.Equal("room1.b", PathsOf(changed));
        Assert.Equal(4, (double)changed["variables"]![0]!["value"]!);
        Assert.Empty(changed["redefined"]!.AsArray());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_new_description_sends_the_whole_row()
    {
        var space = await SpaceWith("room1.a");
        await using var stream = await OpenThePage(space, "order=path");
        await FirstTotalAndPage(stream);

        await api.Put($"{space}/variables/metadata", """{"variables":[{"path":"room1.a","description":"Fan","tags":[]}]}""", HttpStatusCode.NoContent);
        var changed = await stream.NextEventNamed("changed");

        Assert.Equal("Fan", (string?)Assert.Single(changed["redefined"]!.AsArray())!["description"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_new_variable_enters_the_page_and_its_values_follow()
    {
        var space = await SpaceWith("room1.b");
        await using var stream = await OpenThePage(space, "order=path&text=room1");
        await FirstTotalAndPage(stream);

        await Add(space, "room1.a", "room2.z");
        var page = await stream.NextEventNamed("page");
        await Write(space, "room1.a", 7);
        await stream.NextEventNamed("changed", static changed => PathsOf(changed) == "room1.a");

        Assert.Equal("room1.a,room1.b", PathsOf(page));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_outside_the_page_changes_only_the_total()
    {
        var space = await SpaceWith("room1.a");
        await using var stream = await OpenThePage(space, "order=path&take=1");
        await FirstTotalAndPage(stream);

        await Add(space, "room1.z");
        var next = await stream.NextEventWhileTheClockAdvances();
        while (next.EventType == "keepAlive")
        {
            next = await stream.NextEventWhileTheClockAdvances();
        }

        Assert.Equal("total", next.EventType);
        Assert.Equal(2, (int)next.Data["total"]!);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_empty_page_receives_the_first_variable()
    {
        var space = await api.CreateASpace();
        await using var stream = await OpenThePage(space, "");
        var (_, empty) = await FirstTotalAndPage(stream);

        await Add(space, "room1.a");
        var page = await stream.NextEventNamed("page");

        Assert.Equal("", PathsOf(empty));
        Assert.Equal("room1.a", PathsOf(page));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_page_goes_on_when_a_namespace_on_its_own_grain_is_removed()
    {
        var space = await SpaceWith("room1.a");
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"orders"}]}""", HttpStatusCode.NoContent);
        await api.Post($"{space}/namespaces/orders/move-to-its-own-grain", "", HttpStatusCode.NoContent);
        await Add(space, "orders.o1");
        await using var stream = await OpenThePage(space, "order=path");
        var (_, before) = await FirstTotalAndPage(stream);

        await api.Post($"{space}/namespaces/remove", """{"paths":["orders"]}""", HttpStatusCode.NoContent);
        await stream.NextEventNamed("page", static page => PathsOf(page) == "room1.a");
        await Write(space, "room1.a", 9);
        await stream.NextEventNamed("changed", static changed => PathsOf(changed) == "room1.a");

        Assert.Equal("orders.o1,room1.a", PathsOf(before));
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_page_of_a_deleted_space_ends(bool pageIsEmpty)
    {
        var space = pageIsEmpty ? await api.CreateASpace() : await SpaceWith("room1.a");
        await using var stream = await OpenThePage(space, "");
        await FirstTotalAndPage(stream);

        await api.Delete(space);

        await stream.ReadToTheEnd();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_new_namespace_enters_the_page_of_a_text()
    {
        var space = await SpaceWith("hall.light");
        await using var stream = await OpenThePage(space, "text=kitchen");
        await FirstTotalAndPage(stream);

        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"kitchen","description":"Cooking"}]}""", HttpStatusCode.NoContent);
        var found = await stream.NextEventNamed("namespaces", static found => (int)found["total"]! == 1);

        Assert.Equal("Cooking", (string?)found["namespaces"]![0]!["description"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_wrong_page_is_rejected_before_the_stream_starts()
    {
        var space = await api.CreateASpace();

        await api.Get($"{space}/stream/variables?take=0", HttpStatusCode.BadRequest);
    }

    static async Task<(JsonNode Total, JsonNode Page)> FirstTotalAndPage(OpenStream stream)
    {
        Dictionary<string, JsonNode> firstEvents = [];
        while (!firstEvents.ContainsKey("total") || !firstEvents.ContainsKey("page"))
        {
            var (eventType, data) = await stream.NextEventWhileTheClockAdvances();
            firstEvents[eventType] = data;
        }

        return (firstEvents["total"], firstEvents["page"]);
    }

    Task<OpenStream> OpenThePage(string space, string query) => OpenStream.Create(api, HttpMethod.Get, $"{space}/stream/variables?{query}");

    async Task<string> SpaceWith(params string[] paths)
    {
        var space = await api.CreateASpace();
        await Add(space, paths);
        return space;
    }

    Task Add(string space, params string[] paths) =>
        api.Post($"{space}/variables", $$"""{"variables":[{{string.Join(',', paths.Select(static path => $$$$"""{"path":"{{{{path}}}}","definition":{"kind":"plain","type":{"kind":"float"}}}"""))}}]}""");

    Task Write(string space, string path, int value) => api.Post($"{space}/values", $$"""{"values":[{"path":"{{path}}","value":{{value}}}]}""");

    static string PathsOf(JsonNode data) => string.Join(',', data["variables"]!.AsArray().Select(static variable => (string?)variable!["path"]));
}
