namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class TreeToolsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Namespaces_are_created_on_their_own_grain_and_brought_back()
    {
        var agent = await api.CreateASpaceForAnAgent();

        await agent.CallForAText("set_namespaces", """{"namespaces":[{"path":"villa1.room{1..2}","runsOnItsOwnGrain":true},{"path":"villa1","description":"First villa"}]}""");
        var detached = await api.NamespacesOnTheirOwnGrainOf(agent.Space);
        var tree = await agent.Call("get_tree", """{"namespace":"villa1"}""");
        var root = await agent.Call("get_tree");
        await agent.CallForAText("move_namespaces", """{"paths":["villa1.room1"],"destination":"parentGrain"}""");

        Assert.Equal(["villa1.room1", "villa1.room2"], detached.Order());
        Assert.Equal(2, tree["namespaces"]!.AsArray().Count);
        Assert.Equal("First villa", (string?)Assert.Single(root["namespaces"]!.AsArray())!["description"]);
        Assert.Equal(["villa1.room2"], await api.NamespacesOnTheirOwnGrainOf(agent.Space));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_move_that_stops_half_way_says_what_was_already_moved()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.CallForAText("set_namespaces", """{"namespaces":[{"path":"a"},{"path":"b"}]}""");
        await agent.Call("add_variables", """{"variables":[{"path":"b.full","type":{"kind":"float"}}]}""");

        var reason = await agent.CallThatIsRejected("move_namespaces", """{"paths":["a","b"],"destination":"ownGrain"}""");

        Assert.Contains("'b'", reason);
        Assert.Contains("Already done: 1, the last one 'a'; 'b' may have changed in part.", reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_saving_policy_is_set_for_the_space_and_for_one_namespace_and_read_with_the_tree()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.CallForAText("set_namespaces", """{"namespaces":[{"path":"orders","runsOnItsOwnGrain":true}]}""");

        await agent.CallForAText("set_space_values_persistence", """{"policy":{"kind":"everyInterval","interval":"00:00:10"}}""");
        await agent.CallForAText("set_namespace_values_persistence", """{"namespace":"orders","policy":{"kind":"onEveryChange"}}""");
        var chosen = await agent.Call("get_tree", """{"namespace":"orders"}""");
        await agent.CallForAText("set_namespace_values_persistence", """{"namespace":"orders"}""");
        var inherited = await agent.Call("get_tree", """{"namespace":"orders"}""");
        var rejection = await agent.CallThatIsRejected("set_space_values_persistence");

        Assert.Equal("onEveryChange", (string?)chosen["valuesPersistence"]!["policy"]!["kind"]);
        Assert.Equal("everyInterval", (string?)inherited["valuesPersistence"]!["policy"]!["kind"]);
        Assert.Contains("policy", rejection);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_is_removed_with_what_it_holds()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"room1.speed","type":{"kind":"float"}}]}""");

        await agent.CallForAText("remove_namespaces", """{"paths":["room1"]}""");
        var root = await agent.Call("get_tree");

        Assert.Empty(root["namespaces"]!.AsArray());
    }
}
