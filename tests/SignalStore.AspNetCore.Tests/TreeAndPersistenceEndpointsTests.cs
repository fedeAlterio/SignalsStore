using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class TreeAndPersistenceEndpointsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_tree_is_read_one_level_at_a_time()
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"room1","description":"First room"},{"path":"room1.oven"}]}""", HttpStatusCode.NoContent);
        await api.Post($"{space}/variables", """{"variables":[{"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        var root = await api.Get($"{space}/tree");
        var room = await api.Get($"{space}/tree?namespace=room1");
        await api.Post($"{space}/namespaces/remove", """{"paths":["room1"]}""", HttpStatusCode.NoContent);
        var emptied = await api.Get($"{space}/tree");

        JsonAssert.Equal("""{"namespaces":[{"path":"room1","description":"First room","grain":"ofTheNamespaceAbove"}],"variables":[]}""", root);
        Assert.Equal("room1.oven", (string?)Assert.Single(room["namespaces"]!.AsArray())!["path"]);
        Assert.Equal("room1.speed", (string?)Assert.Single(room["variables"]!.AsArray())!["path"]);
        JsonAssert.Equal("""{"namespaces":[],"variables":[]}""", emptied);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_on_its_own_grain_chooses_its_persistence_then_inherits_it_again()
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"orders"}]}""", HttpStatusCode.NoContent);
        await api.Put($"{space}/persistence", """{"policy":{"kind":"everyInterval","interval":"00:00:10"}}""", HttpStatusCode.NoContent);
        await api.Post($"{space}/namespaces/orders/move-to-its-own-grain", "", HttpStatusCode.NoContent);

        await api.Put($"{space}/namespaces/orders/persistence", """{"policy":{"kind":"onEveryChange"}}""", HttpStatusCode.NoContent);
        var chosen = await api.Get($"{space}/persistence?namespace=orders");
        await api.Put($"{space}/namespaces/orders/persistence", """{"policy":null}""", HttpStatusCode.NoContent);
        var inherited = await api.Get($"{space}/persistence?namespace=orders");

        JsonAssert.Equal("""{"policy":{"kind":"onEveryChange"},"chosenByNamespace":"orders"}""", chosen);
        JsonAssert.Equal("""{"policy":{"kind":"everyInterval","interval":"00:00:10"},"chosenByNamespace":null}""", inherited);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_moves_to_its_own_grain_and_back()
    {
        var name = await api.CreateASpaceAndGetItsName();
        var space = $"/api/spaces/{name}";
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"orders"}]}""", HttpStatusCode.NoContent);

        await api.Post($"{space}/namespaces/orders/move-to-its-own-grain", "", HttpStatusCode.NoContent);
        var afterTheMove = await api.NamespacesOnTheirOwnGrainOf(name);
        await api.Post($"{space}/namespaces/orders/bring-back-to-its-parent-grain", "", HttpStatusCode.NoContent);
        var afterTheReturn = await api.NamespacesOnTheirOwnGrainOf(name);

        Assert.Equal(["orders"], afterTheMove);
        Assert.Empty(afterTheReturn);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_new_children_of_a_flagged_namespace_run_on_their_own_grain()
    {
        var name = await api.CreateASpaceAndGetItsName();
        var space = $"/api/spaces/{name}";
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"batches"}]}""", HttpStatusCode.NoContent);

        await api.Post($"{space}/namespaces/batches/run-every-child-on-its-own-grain", "", HttpStatusCode.NoContent);
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"batches.b1"}]}""", HttpStatusCode.NoContent);

        Assert.Equal(["batches.b1"], await api.NamespacesOnTheirOwnGrainOf(name));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_interval_out_of_range_is_rejected()
    {
        var space = await api.CreateASpace();

        await api.Put($"{space}/persistence", """{"policy":{"kind":"everyInterval","interval":"00:00:00"}}""", HttpStatusCode.BadRequest);
    }
}
