using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class ActionsEndpointsTests(SignalStoreApiForTests api)
{
    const string RaiseUpToTen = """{"source":"room1.setpoint = room1.setpoint + amount;","parameters":[{"name":"amount","type":"float"}],"guard":{"condition":"room1.setpoint + amount <= 10","rejectionMessage":"Ten is the limit."},"coalescing":"everyInvocationRuns"}""";

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_is_set_listed_invoked_and_removed()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"room1.setpoint","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        await api.Put($"{space}/actions/Raise", RaiseUpToTen, HttpStatusCode.NoContent);
        var listed = await api.Get($"{space}/actions");
        var invoked = await api.Post($"{space}/actions/invoke", """{"invocations":[{"action":"Raise","arguments":{"amount":8}},{"action":"Raise","arguments":{"amount":8},"caller":"desk"},{"action":"Lower"}]}""");
        await api.Delete($"{space}/actions/Raise");
        var afterTheRemoval = await api.Get($"{space}/actions");

        JsonAssert.Equal($$"""{"actions":[{"name":"Raise","definition":{{RaiseUpToTen}},"reads":[],"writes":["room1.setpoint"]}]}""", listed);
        JsonAssert.Equal("""{"outcomes":[{"kind":"applied","changed":["room1.setpoint"]},{"kind":"rejected","message":"Ten is the limit."},{"kind":"notFound"}]}""", invoked);
        JsonAssert.Equal("""{"actions":[]}""", afterTheRemoval);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_parameter_with_the_name_of_a_variable_is_not_that_variable()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"amount","definition":{"kind":"plain","type":{"kind":"float"}}},{"path":"total","definition":{"kind":"plain","type":{"kind":"float"}}},{"path":"limit","definition":{"kind":"plain","type":{"kind":"float"},"startValue":9}}]}""");

        await api.Put($"{space}/actions/Add", """{"source":"total += amount;","parameters":[{"name":"amount","type":"float"}],"guard":{"condition":"amount < limit"}}""", HttpStatusCode.NoContent);
        var listed = await api.Get($"{space}/actions");

        JsonAssert.Equal("""["limit"]""", listed["actions"]![0]!["reads"]);
        JsonAssert.Equal("""["total"]""", listed["actions"]![0]!["writes"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_that_names_a_missing_variable_is_rejected_with_the_place()
    {
        var space = await api.CreateASpace();

        var rejection = await api.Put($"{space}/actions/Add", """{"source":"total += amount;","parameters":[{"name":"amount","type":"float"}],"guard":{"condition":"amount < limit"}}""", HttpStatusCode.BadRequest);

        Assert.Equal(["The action 'Add' does not compile: (1,1): There is no variable 'total'.", "(1,10): [condition] There is no variable 'limit'."], ((string?)rejection["detail"])!.ReplaceLineEndings("\n").Split('\n'));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_parameter_is_readable_below_the_root_of_every_variable()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"total","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        await api.Put($"{space}/actions/Set", """{"source":"total = Variables.amount;","parameters":[{"name":"amount","type":"float"}]}""", HttpStatusCode.NoContent);
        var listed = await api.Get($"{space}/actions");

        JsonAssert.Equal("[]", listed["actions"]![0]!["reads"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_syntax_error_of_an_action_is_told_before_what_it_writes()
    {
        var space = await api.CreateASpace();

        var rejection = await api.Put($"{space}/actions/Set", """{"source":"totl = 1; if ("}""", HttpStatusCode.BadRequest);

        Assert.StartsWith("The action 'Set' does not compile: (", (string?)rejection["detail"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_without_writes_is_rejected()
    {
        var space = await api.CreateASpace();

        await api.Put($"{space}/actions/Nothing", """{"source":""}""", HttpStatusCode.BadRequest);
    }
}
