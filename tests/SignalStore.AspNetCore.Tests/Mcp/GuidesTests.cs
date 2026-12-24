using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ModelContextProtocol.Extensions.Skills;
using SignalStore.AspNetCore.Mcp.Guides;
using SignalStore.AspNetCore.Mcp.Variables;
using SignalStore.AspNetCore.Streams;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Tree;
using SignalStore.Engine.Tests.Cluster;

namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed partial class GuidesTests(SignalStoreApiForTests api)
{
    const string EveryVariableOfTheExamples = """
        [{"path":"room1.temperature","type":{"kind":"float"},"startValue":85},
         {"path":"room1.count","type":{"kind":"integer"},"startValue":1},
         {"path":"room1.alarm","type":{"kind":"boolean"}},
         {"path":"room1.orders","type":{"kind":"json"},"startValue":[{"status":"open","quantity":2}]}]
        """;

    const string LimitParameter = """[{"name":"limit","type":{"kind":"float"}}]""";

    const string ExampleWithALimit = """{"kind":"function","name":"Example","arguments":[80]}""";

    public static TheoryData<string, string> Examples { get; } = ReadTheExamplesOfTheGuide();

    [Theory(Timeout = TestTimeouts.Test)]
    [MemberData(nameof(Examples))]
    public async Task Every_example_of_the_guide_runs(string kind, string source)
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", $$$$"""{"variables":{{{{EveryVariableOfTheExamples}}}}}""");

        var error = await RunTheExample(agent, kind, JsonSerializer.Serialize(source));

        Assert.Null(error);
    }

    [Fact]
    public void The_guide_states_the_real_limits()
    {
        var guide = AgentGuide.ScriptLanguage.Text;

        Assert.Contains($"at most {InlineComputedScript.MaximumSourceLength:N0} characters, the body of a function {SpaceFunctionLimits.MaximumBodyLength:N0}", guide);
        Assert.Contains($"at most {ScriptLimits.MaximumLoopIterationsAndLocalFunctionCallsPerRun:N0} loop iterations and local function calls together, nested at most {ScriptLimits.MaximumLocalFunctionCallDepth} deep", guide);
        Assert.Contains($"at most {ScriptLimits.MaximumTemporalSlotsPerComputed} places to remember times", guide);
        Assert.Contains($"at most {SpaceFunctionLimits.MaximumFunctionsPerSpace} functions, and a function declares at most {SpaceFunctionLimits.MaximumNamespaceVariables} variables", guide);
        Assert.Contains($"at most {ActionDefinition.MaximumParameters} parameters, {ActionDefinition.MaximumReads} reads and {ActionDefinition.MaximumWrites} writes", guide);
        Assert.Contains($"at most {new EffectCreationLimitsOptions().MaximumCreationsPerMinute} elements per minute", guide);
        Assert.Contains($"at most {new EffectCreationLimitsOptions().MaximumLiveElementsCreatedByEffects:N0} of them", guide);
    }

    [Fact]
    public void The_description_of_a_write_states_the_real_oldest_measure() =>
        Assert.Contains($"more than {MeasurementTimeSettings.MaximumSourceDelay.TotalSeconds} seconds old counts as now", VariableArgumentDescriptions.ValueWrites);

    [Fact]
    public void The_stream_guide_states_the_real_limits()
    {
        var guide = AgentGuide.StreamClient.Text;

        Assert.Contains($"follows 1 to {ValueStreamLimits.MaximumStreamedPaths} variables", guide);
        Assert.Contains($"after {new ServerSentEventStreamOptions().SilenceBeforeAKeepAlive.TotalSeconds} seconds of silence", guide);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Tools_and_skills_give_the_same_guides()
    {
        var skills = await api.Agent.Client.ListSkillsAsync();

        Assert.Equal(["script-language", "stream-client"], skills.Select(static skill => skill.Name).Order());
        Assert.Equal(AgentGuide.ScriptLanguage.Text, await api.Agent.CallForAText("describe_script_language"));
        Assert.Equal(AgentGuide.StreamClient.Text, await api.Agent.CallForAText("describe_stream_client"));
    }

    static Task<string?> RunTheExample(AgentInASpace agent, string kind, string source) => kind switch
    {
        "computed" => RunTheComputed(agent, source),
        "effect" => RunTheEffect(agent, source),
        "action" => RunTheAction(agent, source),
        "scalar" => RunTheScalarFunction(agent, source),
        "computedBody" => RunTheComputedBody(agent, source),
        "effectBody" => RunTheEffectBody(agent, source),
        _ => Task.FromResult<string?>($"The guide has an example of an unknown kind: {kind}.")
    };

    static Task<string?> RunTheComputed(AgentInASpace agent, string source) =>
        SetAndReadTheError(agent, "set_computed_variable", $$"""{"kind":"inline","type":{"kind":"boolean"},"source":{{source}}}""");

    static Task<string?> RunTheEffect(AgentInASpace agent, string source) =>
        SetAndReadTheError(agent, "set_effect_variable", $$"""{"kind":"inline","source":{{source}},"dependsOn":["room1.temperature"]}""");

    static async Task<string?> RunTheAction(AgentInASpace agent, string source)
    {
        await agent.CallForAText("set_action", $$$$"""{"name":"example","definition":{"source":{{{{source}}}},"parameters":[{"name":"amount","type":"integer"}]}}""");
        var outcome = await agent.Call("invoke_action", """{"name":"example","arguments":{"amount":2}}""");
        return (string?)outcome["kind"] == "applied" ? null : outcome.ToJsonString();
    }

    static async Task<string?> RunTheScalarFunction(AgentInASpace agent, string source)
    {
        await SetTheFunction(agent, $$$$"""
            {"kind":"scalar","returnType":{"kind":"float"},"body":{{{{source}}}},
             "parameters":[{"name":"value","type":{"kind":"float"}},{"name":"minimum","type":{"kind":"float"}},{"name":"maximum","type":{"kind":"float"}}]}
            """);
        return await SetAndReadTheError(agent, "set_computed_variable", """{"kind":"inline","type":{"kind":"float"},"source":"Functions.Example(room1.temperature, 0, 120)"}""");
    }

    static async Task<string?> RunTheComputedBody(AgentInASpace agent, string source)
    {
        await SetTheFunction(agent, $$$$"""
            {"kind":"computedBody","parameters":{{{{LimitParameter}}}},"resultType":{"kind":"boolean"},"namespaceVariables":[{"path":"temperature","type":{"kind":"float"}}],"body":{{{{source}}}}}
            """);
        return await SetAndReadTheError(agent, "set_computed_variable", ExampleWithALimit);
    }

    static async Task<string?> RunTheEffectBody(AgentInASpace agent, string source)
    {
        await SetTheFunction(agent, $$"""
            {"kind":"effectBody","parameters":{{LimitParameter}},"body":{{source}},
             "namespaceVariables":[{"path":"temperature","type":{"kind":"float"},"role":"trigger"},{"path":"alarm","type":{"kind":"boolean"},"role":"write"}]}
            """);
        return await SetAndReadTheError(agent, "set_effect_variable", ExampleWithALimit);
    }

    static Task<string> SetTheFunction(AgentInASpace agent, string definition) => agent.CallForAText("set_function", $$$$"""{"name":"Example","definition":{{{{definition}}}}}""");

    static async Task<string?> SetAndReadTheError(AgentInASpace agent, string tool, string script)
    {
        await agent.Call(tool, $$$$"""{"path":"room1.example","script":{{{{script}}}}}""");
        await ClusterConditions.WaitUntil(async () => !IsAnEffectThatNeverRan(await ReadTheExample(agent)), "the example of the guide runs once");
        return (string?)(await ReadTheExample(agent))["error"];
    }

    static bool IsAnEffectThatNeverRan(JsonNode example) => example["value"] is JsonObject effectRuns && (int?)effectRuns["runCount"] == 0;

    static async Task<JsonNode> ReadTheExample(AgentInASpace agent) => (await agent.Call("get_variables", """{"paths":["room1.example"]}"""))["variables"]![0]!;

    static TheoryData<string, string> ReadTheExamplesOfTheGuide()
    {
        var examples = new TheoryData<string, string>();
        foreach (Match example in ExampleOfAScript().Matches(AgentGuide.ScriptLanguage.Text.ReplaceLineEndings("\n")))
        {
            examples.Add(example.Groups["kind"].Value, example.Groups["source"].Value);
        }

        return examples;
    }

    [GeneratedRegex("```csharp (?<kind>[a-zA-Z]+)\n(?<source>.*?)\n```", RegexOptions.Singleline)]
    private static partial Regex ExampleOfAScript();
}
