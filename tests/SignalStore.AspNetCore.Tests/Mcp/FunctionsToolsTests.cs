namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class FunctionsToolsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_function_is_set_listed_and_removed()
    {
        var agent = await api.CreateASpaceForAnAgent();

        await agent.CallForAText("set_function", """{"name":"Double","definition":{"kind":"scalar","parameters":[{"name":"x","type":{"kind":"float"}}],"returnType":{"kind":"float"},"body":"return x * 2;"}}""");
        var listed = await agent.Call("list_functions");
        await agent.CallForAText("remove_function", """{"name":"Double"}""");

        Assert.Equal("Double", (string?)Assert.Single(listed["functions"]!.AsArray())!["name"]);
        JsonAssert.Equal("""{"functions":[]}""", await agent.Call("list_functions"));
    }
}
