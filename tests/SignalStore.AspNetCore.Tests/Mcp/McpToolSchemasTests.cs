using SignalStore.AspNetCore.Mcp.Ranges.Helpers;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Values.Helpers;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class McpToolSchemasTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_tool_and_every_argument_has_a_description()
    {
        var tools = await api.Agent.Client.ListToolsAsync();

        Assert.NotEmpty(tools);
        Assert.All(tools, static tool =>
        {
            Assert.False(string.IsNullOrWhiteSpace(tool.Description), tool.Name);
            foreach (var argument in tool.JsonSchema.GetProperty("properties").EnumerateObject())
            {
                Assert.True(argument.Value.TryGetProperty("description", out _), $"{tool.Name}.{argument.Name} has no description");
                Assert.True(argument.Value.EnumerateObject().Count() > 1, $"{tool.Name}.{argument.Name} does not say its type: {argument.Value}");
            }
        });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_descriptions_state_the_real_limits()
    {
        var tools = (await api.Agent.Client.ListToolsAsync()).ToDictionary(static tool => tool.Name, static tool => tool.JsonSchema.GetRawText() + tool.Description);

        Assert.Contains($"At most {PathPatternHelpers.MaximumPathsPerCall} variables", tools["add_variables"]);
        Assert.Contains($"At most {VariableMetadata.MaximumTagCount} tags of at most {VariableMetadata.MaximumTagLength} characters", tools["set_effect_variable"]);
        Assert.Contains($"{{1,{SpaceName.MaximumLength}}}", tools["create_space"]);
        Assert.All(["list_variables", "search_variable_names", "get_tree", "list_tags"], name => Assert.Contains($"at most {PageRange.MaximumTake}", tools[name]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_schema_of_a_type_names_every_type_that_a_definition_accepts()
    {
        var tools = await api.Agent.Client.ListToolsAsync();

        var schema = tools.Single(static tool => tool.Name == "set_function").JsonSchema.GetRawText();

        Assert.All(VariableTypeNameHelpers.EveryTypeName.Except([VariableTypeNameHelpers.EffectRuns]), name => Assert.Contains($"\"{name}\"", schema));
        Assert.DoesNotContain($"\"{VariableTypeNameHelpers.EffectRuns}\"", schema);
    }
}
