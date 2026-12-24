using System.Net;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class VariablesEndpointsTests(SignalStoreApiForTests api)
{
    const string SpeedAndItsDouble = """
        {"variables":[
          {"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"},"semantics":{"kind":"gauge","unit":"%"},"startValue":1.5},"description":"Fan speed","tags":["Fan"]},
          {"path":"room1.double","definition":{"kind":"computed","script":{"kind":"inline","type":{"kind":"float"},"source":"room1.speed * 2"}}}]}
        """;

    public static TheoryData<string> DefinitionsReadBackAsTheyWereWritten { get; } =
    [
        """{"kind":"plain","type":{"kind":"integer"},"semantics":{"kind":"counter","unit":"kWh"},"startValue":3}""",
        """{"kind":"plain","type":{"kind":"rangedFloat","min":-1,"max":1},"semantics":{"kind":"unspecified"},"startValue":0.5}""",
        """{"kind":"plain","type":{"kind":"stringUnion","allowedValues":["on","off"]},"semantics":{"kind":"unspecified"},"startValue":"off"}""",
        """{"kind":"plain","type":{"kind":"array","elementType":{"kind":"vector3D"}},"semantics":{"kind":"unspecified"},"startValue":[{"x":1,"y":2,"z":3}]}""",
        """{"kind":"plain","type":{"kind":"json"},"semantics":{"kind":"unspecified"},"startValue":null}""",
        """{"kind":"computed","script":{"kind":"inline","type":{"kind":"float"},"source":"room1.speed * 2"},"semantics":{"kind":"rate","unit":"kW"}}""",
        """{"kind":"effect","script":{"kind":"inline","source":"room1.copy = room1.speed;","dependsOn":["room1.speed"]},"start":"atTheFirstChange","pacing":{"kind":"throttled","window":"00:00:05","edges":"leadingAndTrailing"}}""",
        """{"kind":"cronJob","expression":"0 6 * * *","recovery":"fireLatestMissed"}"""
    ];

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Variables_are_added_read_reset_and_removed()
    {
        var space = await api.CreateASpace();

        var added = await api.Post($"{space}/variables", SpeedAndItsDouble);
        await api.Post($"{space}/values", """{"values":[{"path":"room1.speed","value":4}]}""");
        var read = await api.Get($"{space}/variables?paths=room1.speed,room1.double,room1.missing");
        await api.Post($"{space}/variables/reset", """{"paths":["room1.speed"]}""", HttpStatusCode.NoContent);
        var reset = await api.Post($"{space}/variables/read", """{"paths":["room1.double"]}""");
        await api.Post($"{space}/variables/remove", """{"paths":["room1.double"]}""", HttpStatusCode.NoContent);
        var afterTheRemoval = await api.Get($"{space}/variables?paths=room1.speed,room1.double");

        JsonAssert.Equal("""{"added":["room1.speed","room1.double"],"replaced":[],"skipped":[]}""", added);
        Assert.Equal([4, 8], read["variables"]!.AsArray().Select(static variable => (double)variable!["value"]!));
        Assert.Equal("Fan speed", (string?)read["variables"]![0]!["description"]);
        JsonAssert.Equal("""["fan"]""", read["variables"]![0]!["tags"]);
        Assert.Equal(3, (double)reset["variables"]![0]!["value"]!);
        Assert.Equal("room1.speed", (string?)Assert.Single(afterTheRemoval["variables"]!.AsArray())!["path"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task What_a_script_reads_and_writes_is_found_in_its_text()
    {
        var space = await api.CreateASpace();

        await api.Post($"{space}/variables", """
            {"variables":[
              {"path":"kitchen.temperature","definition":{"kind":"plain","type":{"kind":"float"}}},
              {"path":"kitchen.target","definition":{"kind":"plain","type":{"kind":"float"}}},
              {"path":"kitchen.isCold","definition":{"kind":"plain","type":{"kind":"boolean"}}},
              {"path":"kitchen.missing","definition":{"kind":"computed","script":{"kind":"inline","type":{"kind":"float"},"source":"kitchen.target - kitchen.temperature"}}},
              {"path":"kitchen.watch","definition":{"kind":"effect","script":{"kind":"inline","source":"kitchen.isCold = kitchen.temperature < kitchen.target;","dependsOn":["kitchen.temperature"]}}}]}
            """);
        var read = await api.Get($"{space}/variables?paths=kitchen.missing,kitchen.watch,kitchen.target");

        JsonAssert.Equal("""["kitchen.target","kitchen.temperature"]""", read["variables"]![0]!["reads"]);
        JsonAssert.Equal("""["kitchen.target"]""", read["variables"]![1]!["reads"]);
        JsonAssert.Equal("""["kitchen.isCold"]""", read["variables"]![1]!["writes"]);
        JsonAssert.Equal("[]", read["variables"]![2]!["reads"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [MemberData(nameof(DefinitionsReadBackAsTheyWereWritten))]
    public async Task A_definition_is_read_back_as_it_was_written(string definition)
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"}}},{"path":"room1.copy","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        await api.Post($"{space}/variables", $$"""{"variables":[{"path":"room1.subject","definition":{{definition}}}]}""");
        var read = await api.Get($"{space}/variables?paths=room1.subject");

        JsonAssert.Equal(definition, read["variables"]![0]!["definition"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_conflict_policy_decides_what_happens_to_a_variable_that_exists()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", SpeedAndItsDouble);

        await api.Post($"{space}/variables", SpeedAndItsDouble, HttpStatusCode.BadRequest);
        var skipped = await api.Post($"{space}/variables", SpeedAndItsDouble.TrimEnd().TrimEnd('}') + ""","conflictPolicy":"skip"}""");

        JsonAssert.Equal("""{"added":[],"replaced":[],"skipped":["room1.speed","room1.double"]}""", skipped);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"kind":"plain","type":{"kind":"float"},"startValue":"hot"}""", "Float")]
    [InlineData("""{"kind":"plain","type":{"kind":"decimal"}}""", "decimal")]
    [InlineData("""{"kind":"plain","type":"float"}""", "type")]
    [InlineData("""{"kind":"plain","type":{"kind":"effectRuns"}}""", "EffectRuns")]
    [InlineData("""{"kind":"plain","type":{"kind":"float"},"semantics":{"kind":"counter","unit":"kW"}}""", "cumulative")]
    [InlineData("""{"kind":"plain","type":{"kind":"float"},"semantics":{"kind":"gauge","unit":"parsec"}}""", "parsec")]
    [InlineData("""{"kind":"computed","script":{"kind":"inline","type":{"kind":"stringUnion","allowedValues":["a"]},"source":"1"}}""", "StringUnion")]
    [InlineData("""{"kind":"computed","script":{"kind":"inline","type":{"kind":"float"},"source":"room1.nothing * 2"}}""", "room1.nothing")]
    [InlineData("""{"kind":"computed","script":{"kind":"function","name":"Missing","arguments":[]}}""", "Missing")]
    [InlineData("""{"kind":"cronJob","expression":"every day"}""", "every day")]
    [InlineData("""{"kind":"wish"}""", "wish")]
    public async Task A_wrong_definition_is_rejected_with_its_reason(string definition, string reason)
    {
        var space = await api.CreateASpace();

        var problem = await api.Post($"{space}/variables", $$"""{"variables":[{"path":"room1.subject","definition":{{definition}}}]}""", HttpStatusCode.BadRequest);

        Assert.Contains(reason, (string?)problem["detail"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_metadata_changes_without_touching_the_value()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", SpeedAndItsDouble);

        await api.Put($"{space}/variables/metadata", """{"variables":[{"path":"room1.speed","description":"Main fan","tags":["fast"]}]}""", HttpStatusCode.NoContent);
        var read = await api.Get($"{space}/variables?paths=room1.speed");

        Assert.Equal("Main fan", (string?)read["variables"]![0]!["description"]);
        Assert.Equal(1.5, (double)read["variables"]![0]!["value"]!);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_error_of_a_computed_variable_is_readable()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """
            {"variables":[
              {"path":"room1.divisor","definition":{"kind":"plain","type":{"kind":"integer"},"startValue":2}},
              {"path":"room1.ratio","definition":{"kind":"computed","script":{"kind":"inline","type":{"kind":"integer"},"source":"10 / room1.divisor"}}}]}
            """);

        await api.Post($"{space}/values", """{"values":[{"path":"room1.divisor","value":0}]}""");
        var read = await api.Get($"{space}/variables?paths=room1.ratio");

        Assert.NotNull((string?)read["variables"]![0]!["error"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("variables", "paths")]
    [InlineData("variables?paths=", "paths")]
    [InlineData("variables?paths=1bad", "1bad")]
    public async Task Wrong_paths_in_the_query_are_rejected(string url, string reason)
    {
        var space = await api.CreateASpace();

        var problem = await api.Get($"{space}/{url}", HttpStatusCode.BadRequest);

        Assert.Contains(reason, (string?)problem["detail"]);
    }
}
