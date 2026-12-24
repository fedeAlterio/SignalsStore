namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class ActionsToolsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_is_set_invoked_listed_and_removed()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"room1.target","type":{"kind":"float"}}]}""");

        await agent.CallForAText("set_action", """
            {"name":"setTarget","definition":{"source":"room1.target = value;","parameters":[{"name":"value","type":"float"}],"guard":{"condition":"value <= 100","rejectionMessage":"Too high"}}}
            """);
        var applied = await agent.Call("invoke_action", """{"name":"setTarget","arguments":{"value":42}}""");
        var rejected = await agent.Call("invoke_action", """{"name":"setTarget","arguments":{"value":420}}""");
        var listed = await agent.Call("list_actions");
        await agent.CallForAText("remove_action", """{"name":"setTarget"}""");

        JsonAssert.Equal("""{"kind":"applied","changed":["room1.target"]}""", applied);
        JsonAssert.Equal("""{"kind":"rejected","message":"Too high"}""", rejected);
        Assert.Equal("setTarget", (string?)Assert.Single(listed["actions"]!.AsArray())!["name"]);
        JsonAssert.Equal("""{"actions":[]}""", await agent.Call("list_actions"));
    }
}
