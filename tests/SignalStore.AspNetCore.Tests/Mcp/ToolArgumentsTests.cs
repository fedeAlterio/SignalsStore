using ModelContextProtocol;

namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class ToolArgumentsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_limit_on_the_paths_holds_when_no_variable_is_given()
    {
        var agent = await api.CreateASpaceForAnAgent();

        var reason = await agent.CallThatIsRejected("add_variables", """{"variables":[],"namespaces":["a{1..200000}"]}""");

        Assert.Contains("variables", reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_path_with_too_many_ranges_is_rejected()
    {
        var agent = await api.CreateASpaceForAnAgent();
        var path = $"a{string.Concat(Enumerable.Repeat("{1..1}", 50))}";

        var reason = await agent.CallThatIsRejected("add_variables", $$$"""{"variables":[{"path":"{{{path}}}","type":{"kind":"float"}}]}""");

        Assert.Contains("ranges", reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_leading_zeros_of_a_range_are_kept()
    {
        var agent = await api.CreateASpaceForAnAgent();

        await agent.Call("add_variables", """{"variables":[{"path":"sensor{08..10}","type":{"kind":"float"}}]}""");
        var names = await agent.Call("search_variable_names", """{"order":"path"}""");

        JsonAssert.Equal("""["sensor08","sensor09","sensor10"]""", names["paths"]!);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("add_variables", """{"variables":[{"path":"a","type":{"kind":"float"}}],"namespaces":[]}""")]
    [InlineData("set_cron_job_variable", """{"path":"start","expression":"not a schedule","namespaces":[]}""")]
    [InlineData("set_computed_variable", """{"path":"double","script":{"kind":"function","name":"Missing","arguments":[]},"namespaces":[]}""")]
    public async Task An_empty_list_of_namespaces_is_rejected(string tool, string arguments)
    {
        var agent = await api.CreateASpaceForAnAgent();

        Assert.Contains("namespaces", await agent.CallThatIsRejected(tool, arguments));
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("add_variables", "variables")]
    [InlineData("write_values", "values")]
    [InlineData("get_variables", "paths")]
    [InlineData("set_namespaces", "namespaces")]
    [InlineData("list_variables", "types")]
    public async Task A_null_inside_a_list_is_explained(string tool, string list)
    {
        var agent = await api.CreateASpaceForAnAgent();

        Assert.Contains($"'{list}' holds a null", await agent.CallThatIsRejected(tool, $$"""{"{{list}}":[null]}"""));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_null_argument_counts_as_left_out()
    {
        var agent = await api.CreateASpaceForAnAgent();

        var missing = await agent.CallThatIsRejected("get_variables", """{"paths":null}""");
        var page = await agent.Call("list_variables", """{"text":null,"tags":null,"take":null}""");

        Assert.Contains("paths", missing);
        Assert.Equal(0, (int)page["total"]!);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_unknown_tool_is_an_error_of_the_protocol()
    {
        var error = await Assert.ThrowsAsync<McpProtocolException>(() => api.Agent.Call("no_such_tool"));

        Assert.Contains("no_such_tool", error.Message);
    }
}
