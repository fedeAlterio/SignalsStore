using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class StreamTreeChildrenEndpointTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_children_are_sent_again_only_when_they_change()
    {
        var space = await SpaceWithLineOne();
        await using var stream = await OpenTheChildren(space, "room1");
        var first = await stream.NextEventNamed("children");

        await api.Post($"{space}/values", """{"values":[{"path":"room1.speed","value":4}]}""");
        await Add(space, "room2.speed");
        await Add(space, "room1.stove.force");
        var second = await stream.NextEventNamed("children");

        JsonAssert.Equal("""{"namespaces":[],"variables":[{"path":"room1.speed","kind":"plain","type":{"kind":"float"}}]}""", first);
        JsonAssert.Equal("""{"namespaces":[{"path":"room1.stove","description":"","grain":"ofTheNamespaceAbove"}],"variables":[{"path":"room1.speed","kind":"plain","type":{"kind":"float"}}]}""", second);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_children_of_the_root_are_followed_without_a_namespace()
    {
        var space = await SpaceWithLineOne();
        await using var stream = await OpenStream.Create(api, HttpMethod.Get, $"{space}/stream/tree");
        await stream.NextEventNamed("children");

        await Add(space, "room2.speed");
        var second = await stream.NextEventNamed("children");

        Assert.Equal(["room1", "room2"], second["namespaces"]!.AsArray().Select(static child => (string?)child!["path"]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_children_of_a_namespace_on_its_own_grain_are_followed()
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"orders"}]}""", HttpStatusCode.NoContent);
        await api.Post($"{space}/namespaces/orders/move-to-its-own-grain", "", HttpStatusCode.NoContent);
        await using var stream = await OpenTheChildren(space, "orders");
        await stream.NextEventNamed("children");

        await Add(space, "orders.o1");
        var second = await stream.NextEventNamed("children");

        Assert.Equal("orders.o1", (string?)Assert.Single(second["variables"]!.AsArray())!["path"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_stream_ends_when_the_namespace_or_the_space_is_removed(bool wholeSpace)
    {
        var space = await SpaceWithLineOne();
        await using var stream = await OpenTheChildren(space, "room1");
        await stream.NextEventNamed("children");

        await (wholeSpace ? api.Delete(space) : api.Post($"{space}/namespaces/remove", """{"paths":["room1"]}""", HttpStatusCode.NoContent));

        await stream.ReadToTheEnd();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_that_does_not_exist_is_rejected_before_the_stream_starts()
    {
        var space = await api.CreateASpace();

        await api.Get($"{space}/stream/tree?namespace=nowhere", HttpStatusCode.BadRequest);
    }

    Task<OpenStream> OpenTheChildren(string space, string namespacePath) => OpenStream.Create(api, HttpMethod.Get, $"{space}/stream/tree?namespace={namespacePath}");

    async Task<string> SpaceWithLineOne()
    {
        var space = await api.CreateASpace();
        await Add(space, "room1.speed");
        return space;
    }

    Task Add(string space, string path) => api.Post($"{space}/variables", $$$$"""{"variables":[{"path":"{{{{path}}}}","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");
}
