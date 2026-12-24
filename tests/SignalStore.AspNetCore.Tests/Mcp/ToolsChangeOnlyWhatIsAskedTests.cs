namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class ToolsChangeOnlyWhatIsAskedTests(SignalStoreApiForTests api)
{
    const string TotalOfTheNamespace = """
        {"name":"Total","definition":{"kind":"computedBody","parameters":[],"resultType":{"kind":"integer"},
         "namespaceVariables":[{"path":"count","type":{"kind":"integer"}}],"body":"ComputedBody.Create(() => Platform.This.Variables.count)"}}
        """;

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_set_again_without_a_description_keeps_it()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.CallForAText("set_namespaces", """{"namespaces":[{"path":"villa","description":"First villa"}]}""");

        await agent.CallForAText("set_namespaces", """{"namespaces":[{"path":"villa","runsOnItsOwnGrain":true}]}""");
        var tree = await agent.Call("get_tree");

        Assert.Equal("First villa", (string?)tree["namespaces"]![0]!["description"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Namespaces_can_be_set_twice_in_the_same_way()
    {
        var agent = await api.CreateASpaceForAnAgent();
        const string Namespaces = """{"namespaces":[{"path":"villa","runsOnItsOwnGrain":true},{"path":"orders","everyChildRunsOnItsOwnGrain":true},{"path":"orders.first","runsOnItsOwnGrain":true}]}""";

        await agent.CallForAText("set_namespaces", Namespaces);
        await agent.CallForAText("set_namespaces", Namespaces);

        Assert.Equal(["orders.first", "villa"], (await api.NamespacesOnTheirOwnGrainOf(agent.Space)).Order());
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("set_namespaces", """{"namespaces":[{"path":"villa{1..4}"},{"path":"villa2","runsOnItsOwnGrain":true}]}""", "'villa2'")]
    [InlineData("change_variable_metadata", """{"changes":[{"path":"a","description":"New"},{"path":"a","tags":["x"]}]}""", "'a'")]
    public async Task A_path_named_twice_is_rejected(string tool, string arguments, string path)
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"a","type":{"kind":"float"}}]}""");

        var reason = await agent.CallThatIsRejected(tool, arguments);

        Assert.Contains(path, reason);
        Assert.Contains("more than once", reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_variables_tells_the_paths_where_there_was_none()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"a","type":{"kind":"float"}}]}""");

        var answer = await agent.CallForAText("remove_variables", """{"paths":["a","a","mistyped"]}""");

        Assert.StartsWith("Removed 1 variables.", answer);
        Assert.Contains("'mistyped'", answer);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"namespaces":[{"path":"room1"}]}""")]
    [InlineData("""{"namespaces":[{"path":"room1","runsOnItsOwnGrain":true}]}""")]
    public async Task Removing_a_function_names_the_variables_it_stops_on_every_grain(string namespaces)
    {
        var agent = await api.CreateASpaceForAnAgent();
        await SetAVariableComputedByTheFunction(agent, namespaces);

        var answer = await agent.CallForAText("remove_function", """{"name":"Total"}""");

        Assert.Contains("'room1.total'", answer);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"namespaces":[{"path":"room1"}]}""")]
    [InlineData("""{"namespaces":[{"path":"room1","runsOnItsOwnGrain":true}]}""")]
    public async Task Changing_a_function_names_the_variables_it_stops_on_every_grain(string namespaces)
    {
        var agent = await api.CreateASpaceForAnAgent();
        await SetAVariableComputedByTheFunction(agent, namespaces);

        var answer = await agent.CallForAText("set_function", TotalOfTheNamespace.Replace("\"resultType\":{\"kind\":\"integer\"}", "\"resultType\":{\"kind\":\"float\"}"));

        Assert.Contains("'room1.total'", answer);
    }

    static async Task SetAVariableComputedByTheFunction(AgentInASpace agent, string namespaces)
    {
        await agent.CallForAText("set_namespaces", namespaces);
        await agent.Call("add_variables", """{"variables":[{"path":"room1.count","type":{"kind":"integer"},"startValue":4}]}""");
        await agent.CallForAText("set_function", TotalOfTheNamespace);
        await agent.Call("set_computed_variable", """{"path":"room1.total","script":{"kind":"function","name":"Total","arguments":[]}}""");
    }
}
