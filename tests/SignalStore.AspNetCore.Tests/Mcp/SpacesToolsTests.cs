namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class SpacesToolsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_agent_creates_lists_and_deletes_a_space()
    {
        var created = await api.Agent.Call("create_space", """{"name":"made-by-an-agent"}""");
        var listed = await api.Agent.Call("list_spaces");
        await api.Agent.CallForAText("delete_space", """{"name":"made-by-an-agent"}""");
        var listedAfterwards = await api.Agent.Call("list_spaces");

        Assert.Equal("made-by-an-agent", (string?)created["name"]);
        Assert.Contains("made-by-an-agent", listed.ToJsonString());
        Assert.DoesNotContain("made-by-an-agent", listedAfterwards.ToJsonString());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_name_that_is_already_used_is_explained_to_the_agent()
    {
        await api.Agent.Call("create_space", """{"name":"used-twice"}""");

        var reason = await api.Agent.CallThatIsRejected("create_space", """{"name":"used-twice"}""");

        Assert.Contains("used-twice", reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_name_that_is_not_valid_is_explained_to_the_agent()
    {
        var reason = await api.Agent.CallThatIsRejected("create_space", """{"name":"Not Valid"}""");

        Assert.Contains("Not Valid", reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_argument_that_is_missing_is_named_to_the_agent()
    {
        var reason = await api.Agent.CallThatIsRejected("create_space", "{}");

        Assert.Contains("name", reason);
    }
}
