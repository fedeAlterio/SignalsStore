using System.Net;
using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class CheckVariablesEndpointTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_answers_the_first_value_and_adds_nothing()
    {
        var space = await SpaceWithASpeedOfThree();

        var check = await api.Post($"{space}/variables/check", Computed("room2.double", "room1.speed * 2"));

        var variable = Assert.Single(check["variables"]!.AsArray())!;
        Assert.Equal("room2.double", (string?)variable["path"]);
        Assert.Equal(6, (double)variable["value"]!);
        await AssertOnlyTheSpeedExists(space);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_of_an_existing_variable_leaves_it_as_it_was()
    {
        var space = await SpaceWithASpeedOfThree();
        await api.Post($"{space}/variables", Computed("room1.double", "room1.speed * 2"));

        var check = await api.Post($"{space}/variables/check", Computed("room1.double", "room1.speed * 5", "overwrite"));
        await api.Post($"{space}/values", """{"values":[{"path":"room1.speed","value":4}]}""");

        Assert.Equal(15, (double)check["variables"]![0]!["value"]!);
        Assert.Equal(8, (double)(await api.Get($"{space}/variables?paths=room1.double"))["variables"]![0]!["value"]!);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("room1.double", "room1.speed * nothing")]
    [InlineData("room1.double", "room1.double * 2")]
    [InlineData("room1.speed.below", "1")]
    [InlineData("room1.speed", "1")]
    public async Task What_could_not_be_added_is_rejected_with_the_same_answer(string path, string source)
    {
        var space = await SpaceWithASpeedOfThree();
        var variables = Computed(path, source);

        var refusal = await Refusal($"{space}/variables/check", variables);

        JsonAssert.Equal((await Refusal($"{space}/variables", variables)).ToJsonString(), refusal);
        await AssertOnlyTheSpeedExists(space);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_on_another_grain_follows_nothing_afterwards()
    {
        var space = await SpaceWithASpeedOfThree();
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"orders"}]}""", HttpStatusCode.NoContent);
        await api.Post($"{space}/namespaces/orders/move-to-its-own-grain", "", HttpStatusCode.NoContent);

        var check = await api.Post($"{space}/variables/check", Computed("orders.double", "room1.speed * 2"));
        await api.Post($"{space}/variables/remove", """{"paths":["room1.speed"]}""", HttpStatusCode.NoContent);

        Assert.Equal(6, (double)check["variables"]![0]!["value"]!);
    }

    async Task<string> SpaceWithASpeedOfThree()
    {
        var space = await api.CreateASpace();
        await api.Post($"{space}/variables", """{"variables":[{"path":"room1.speed","definition":{"kind":"plain","type":{"kind":"float"},"startValue":3}}]}""");
        return space;
    }

    async Task AssertOnlyTheSpeedExists(string space)
    {
        var page = await api.Get($"{space}/variables/search");
        Assert.Equal("room1.speed", (string?)Assert.Single(page["variables"]!.AsArray())!["path"]);
        Assert.Single((await api.Get($"{space}/tree"))["namespaces"]!.AsArray());
    }

    async Task<JsonNode> Refusal(string url, string variables)
    {
        using var response = await api.Client.PostAsync(url, new StringContent(variables, System.Text.Encoding.UTF8, "application/json"));
        Assert.InRange((int)response.StatusCode, 400, 499);
        var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        problem.Remove("traceId");
        return problem;
    }

    static string Computed(string path, string source, string conflictPolicy = "fail") =>
        $$$$"""{"conflictPolicy":"{{{{conflictPolicy}}}}","variables":[{"path":"{{{{path}}}}","definition":{"kind":"computed","script":{"kind":"inline","type":{"kind":"float"},"source":"{{{{source}}}}"}}}]}""";
}
