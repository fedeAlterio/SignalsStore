using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class FunctionsEndpointsTests(SignalStoreApiForTests api)
{
    const string Scaled = """{"kind":"computedBody","parameters":[{"name":"factor","type":{"kind":"float"}},{"name":"offset","type":{"kind":"float"},"default":1}],"resultType":{"kind":"float"},"namespaceVariables":[{"path":"raw","type":{"kind":"float"}}],"body":"ComputedBody.Create(() => Platform.This.Variables.raw * factor + offset)"}""";

    public static TheoryData<string> FunctionsReadBackAsTheyWereWritten { get; } =
    [
        """{"kind":"scalar","parameters":[{"name":"x","type":{"kind":"float"}}],"returnType":{"kind":"float"},"body":"return x * 2;"}""",
        Scaled,
        """{"kind":"effectBody","parameters":[],"namespaceVariables":[{"path":"raw","type":{"kind":"float"},"role":"trigger"},{"path":"copy","type":{"kind":"float"},"role":"write"}],"body":"EffectBody.Create(async () => { Platform.This.Variables.copy = Platform.This.Variables.raw; })"}"""
    ];

    [Theory(Timeout = TestTimeouts.Test)]
    [MemberData(nameof(FunctionsReadBackAsTheyWereWritten))]
    public async Task A_function_is_read_back_as_it_was_written_and_removed(string definition)
    {
        var space = await api.CreateASpace();

        var change = await api.Put($"{space}/functions/Subject", definition);
        var listed = await api.Get($"{space}/functions");
        await api.Delete($"{space}/functions/Subject", HttpStatusCode.OK);
        var afterTheRemoval = await api.Get($"{space}/functions");

        JsonAssert.Equal("{}", change);
        JsonAssert.Equal($$"""{"functions":[{"name":"Subject","definition":{{definition}}}]}""", listed);
        JsonAssert.Equal("""{"functions":[]}""", afterTheRemoval);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_variable_takes_its_body_type_and_default_arguments_from_a_function()
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/functions/Scaled", Scaled);

        await api.Post($"{space}/variables", """
            {"variables":[
              {"path":"room1.raw","definition":{"kind":"plain","type":{"kind":"float"},"startValue":3}},
              {"path":"room1.scaled","definition":{"kind":"computed","script":{"kind":"function","name":"Scaled","arguments":[2]}}}]}
            """);
        var read = await api.Get($"{space}/variables?paths=room1.scaled");

        Assert.Equal(7, (double)read["variables"]![0]!["value"]!);
        JsonAssert.Equal("""{"kind":"computed","script":{"kind":"function","name":"Scaled","arguments":[2,1]},"semantics":{"kind":"unspecified"}}""", read["variables"]![0]!["definition"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"kind":"function","name":"Scaled","arguments":["two"]}""", "factor")]
    [InlineData("""{"kind":"function","name":"Scaled","arguments":[]}""", "Scaled")]
    [InlineData("""{"kind":"function","name":"Scaled","arguments":[1,2,3]}""", "3")]
    public async Task Wrong_arguments_are_rejected_with_their_reason(string script, string reason)
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/functions/Scaled", Scaled);

        var problem = await api.Post($"{space}/variables", $$$"""{"variables":[{"path":"room1.scaled","definition":{"kind":"computed","script":{{{script}}}}}]}""", HttpStatusCode.BadRequest);

        Assert.Contains(reason, (string?)problem["detail"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_function_that_does_not_compile_is_rejected()
    {
        var space = await api.CreateASpace();

        await api.Put($"{space}/functions/Broken", """{"kind":"scalar","parameters":[],"returnType":{"kind":"float"},"body":"return nothing;"}""", HttpStatusCode.BadRequest);
    }
}
