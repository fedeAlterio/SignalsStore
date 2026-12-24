namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class WriteValuesEndpointTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_write_has_its_outcome()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        var result = await api.Post($"{space}/values", """{"values":[{"path":"room1.speed","value":2.5},{"path":"room1.speed","value":"fast"},{"path":"room1.missing","value":1}]}""");

        Assert.Equal(["written", "rejected", "rejected"], result["outcomes"]!.AsArray().Select(static outcome => (string)outcome!["kind"]!));
        Assert.Contains("Float", (string?)result["outcomes"]![1]!["reason"]);
        Assert.Contains("room1.missing", (string?)result["outcomes"]![2]!["reason"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_missing_variable_is_created_with_the_declared_type_and_keeps_the_instant_of_its_first_sample()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");
        var measuredAt = DateTimeOffset.UtcNow;

        var result = await api.Post($"{space}/values", $$$"""
            {"values":[
              {"path":"room1.count","value":1,"measuredAt":"{{{measuredAt:O}}}","createAs":{"kind":"integer"}},
              {"path":"room1.speed","value":3,"createAs":{"kind":"float"}},
              {"path":"room1.count","value":2,"measuredAt":"{{{measuredAt.AddTicks(1):O}}}","createAs":{"kind":"integer"}}]}
            """);
        var read = await api.Get($"{space}/variables?paths=room1.count,room1.speed");

        Assert.Equal(["written", "written", "written"], result["outcomes"]!.AsArray().Select(static outcome => (string)outcome!["kind"]!));
        Assert.Equal([2, 3], read["variables"]!.AsArray().Select(static variable => (double)variable!["value"]!));
        Assert.Equal(measuredAt.AddTicks(1), (DateTimeOffset)read["variables"]![0]!["valueChangedAt"]!);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_that_cannot_be_created_rejects_only_its_own_write()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"a.n","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        var written = await api.Post($"{space}/values", """{"values":[{"path":"a.n","value":99},{"path":"a","value":1,"createAs":{"kind":"float"}},{"path":"ok.v","value":1,"createAs":{"kind":"float"}}]}""");

        Assert.Equal(["written", "rejected", "written"], written["outcomes"]!.AsArray().Select(static outcome => (string?)outcome!["kind"]));
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"kind":"float"}""", "\"abc\"")]
    [InlineData("""{"kind":"rangedFloat","min":0,"max":1}""", "5")]
    public async Task A_rejected_value_does_not_create_its_variable(string type, string value)
    {
        var space = await api.CreateASpace();

        var written = await api.Post($"{space}/values", $$"""{"values":[{"path":"w.v","value":{{value}},"createAs":{{type}}}]}""");
        var read = await api.Get($"{space}/variables?paths=w.v");

        Assert.Equal("rejected", (string?)written["outcomes"]![0]!["kind"]);
        Assert.Empty(read["variables"]!.AsArray());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_text_that_is_not_valid_unicode_rejects_only_its_own_write()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"a.n","definition":{"kind":"plain","type":{"kind":"float"}}},{"path":"a.s","definition":{"kind":"plain","type":{"kind":"string"}}}]}""");

        var written = await api.Post($"{space}/values", """{"values":[{"path":"a.s","value":"\ud800"},{"path":"a.n","value":7}]}""");

        Assert.Equal(["rejected", "written"], written["outcomes"]!.AsArray().Select(static outcome => (string?)outcome!["kind"]));
    }
}
