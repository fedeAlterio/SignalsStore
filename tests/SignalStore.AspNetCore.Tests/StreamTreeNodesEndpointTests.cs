using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class StreamTreeNodesEndpointTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_children_of_several_nodes_arrive_in_one_stream()
    {
        var space = await SpaceWithTwoLines();
        await using var stream = await Follow(space, """{"includesTheRoot":true,"namespaces":["room1"]}""");

        var ofTheRoot = await stream.NextEventNamed("children", static data => !data.AsObject().ContainsKey("namespace"));
        await Add(space, "room1.force");
        var ofTheLine = await stream.NextEventNamed("children", static data => (string?)data["namespace"] == "room1" && data["variables"]!.AsArray().Count == 2);

        Assert.Equal(["room1", "room2"], ofTheRoot["namespaces"]!.AsArray().Select(static child => (string?)child!["path"]));
        Assert.Equal(["room1.force", "room1.speed"], ofTheLine["variables"]!.AsArray().Select(static child => (string?)child!["path"]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_removed_namespace_is_told_as_missing_and_the_others_go_on()
    {
        var space = await SpaceWithTwoLines();
        await using var stream = await Follow(space, """{"includesTheRoot":false,"namespaces":["room1","room2"]}""");
        await stream.NextEventNamed("children");

        await api.Post($"{space}/namespaces/remove", """{"paths":["room1"]}""", HttpStatusCode.NoContent);
        var missing = await stream.NextEventNamed("missing");
        await Add(space, "room2.force");
        var ofTheOther = await stream.NextEventNamed("children", static data => data["variables"]!.AsArray().Count == 2);

        JsonAssert.Equal("""{"namespace":"room1"}""", missing);
        Assert.Equal("room2", (string?)ofTheOther["namespace"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_stream_stays_open_when_all_its_namespaces_are_missing()
    {
        var space = await SpaceWithTwoLines();
        await using var stream = await Follow(space, """{"includesTheRoot":false,"namespaces":["nowhere"]}""");

        await stream.NextEventNamed("missing");

        for (var silence = 0; silence < 20; silence++)
        {
            await stream.NextEventNamed("keepAlive");
        }
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_stream_ends_when_the_space_is_deleted()
    {
        var space = await SpaceWithTwoLines();
        await using var stream = await Follow(space, """{"includesTheRoot":true,"namespaces":["room1"]}""");
        await stream.NextEventNamed("children");

        await api.Delete(space);

        await stream.ReadToTheEnd();
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(0)]
    [InlineData(201)]
    public async Task A_stream_of_too_few_or_too_many_nodes_is_rejected(int followedNamespaces)
    {
        var space = await api.CreateASpace();
        var paths = string.Join(',', Enumerable.Range(0, followedNamespaces).Select(static index => $"\"n{index}\""));

        await api.Post($"{space}/stream/tree", $$"""{"includesTheRoot":false,"namespaces":[{{paths}}]}""", HttpStatusCode.BadRequest);
    }

    Task<OpenStream> Follow(string space, string nodes) => OpenStream.Create(api, HttpMethod.Post, $"{space}/stream/tree", nodes);

    async Task<string> SpaceWithTwoLines()
    {
        var space = await api.CreateASpace();
        await Add(space, "room1.speed");
        await Add(space, "room2.speed");
        return space;
    }

    Task Add(string space, string path) => api.Post($"{space}/variables", $$$$"""{"variables":[{"path":"{{{{path}}}}","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");
}
