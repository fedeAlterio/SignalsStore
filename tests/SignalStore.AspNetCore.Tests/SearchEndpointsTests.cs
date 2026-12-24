using System.Net;
using System.Text.Json.Nodes;

namespace SignalStore.AspNetCore.Tests;

[Collection(SignalStoreApiCollection.Name)]
public sealed class SearchEndpointsTests(SignalStoreApiForTests api)
{
    const string FourVariables = """
        {"variables":[
            {"path":"stove.speed","description":"Fan 100% SPEED","tags":["drive","a,b"],"definition":{"kind":"plain","type":{"kind":"float"}}},
            {"path":"oven.temperature","tags":["heat","drive"],"definition":{"kind":"plain","type":{"kind":"float"}}},
            {"path":"oven.on","tags":["heat"],"definition":{"kind":"plain","type":{"kind":"boolean"}}},
            {"path":"oven.double","definition":{"kind":"computed","script":{"kind":"inline","type":{"kind":"float"},"source":"oven.temperature * 2"}}}]}
        """;

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("order=path", 4, "oven.double,oven.on,oven.temperature,stove.speed")]
    [InlineData("order=path&skip=1&take=2", 4, "oven.on,oven.temperature")]
    [InlineData("order=path&skip=9", 4, "")]
    [InlineData("text=fan%20100%25%20Speed", 1, "stove.speed")]
    [InlineData("types=boolean", 1, "oven.on")]
    [InlineData("order=path&types=boolean&types=float&kinds=plain", 3, "oven.on,oven.temperature,stove.speed")]
    [InlineData("kinds=computed", 1, "oven.double")]
    [InlineData("tags=heat&tags=Drive", 1, "oven.temperature")]
    [InlineData("tags=a,b", 1, "stove.speed")]
    [InlineData("text=nothing", 0, "")]
    public async Task A_search_answers_the_total_and_the_whole_variables_of_the_page(string query, int total, string paths)
    {
        var space = await SpaceWithTheFourVariables();

        var page = await api.Get($"{space}/variables/search?{query}");

        Assert.Equal(total, (int)page["total"]!);
        Assert.Equal(paths, string.Join(',', page["variables"]!.AsArray().Select(static variable => (string?)variable!["path"])));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_found_variable_has_its_value_and_its_definition()
    {
        var space = await SpaceWithTheFourVariables();
        await api.Post($"{space}/values", """{"values":[{"path":"stove.speed","value":4}]}""");

        var page = await api.Get($"{space}/variables/search?text=stove");

        var variable = Assert.Single(page["variables"]!.AsArray())!;
        Assert.Equal(4, (double)variable["value"]!);
        Assert.Equal("plain", (string?)variable["definition"]!["kind"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("take=0")]
    [InlineData("take=501")]
    [InlineData("skip=-1")]
    [InlineData("types=decimal")]
    [InlineData("kinds=Plain")]
    [InlineData("order=value")]
    [InlineData("take=many")]
    public async Task A_wrong_search_is_rejected(string query)
    {
        var space = await api.CreateASpace();

        await api.Get($"{space}/variables/search?{query}", HttpStatusCode.BadRequest);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("text=COOKING", 2, "kitchen,kitchen.shelf")]
    [InlineData("text=kitchen", 2, "kitchen,kitchen.shelf")]
    [InlineData("text=kitchen&skip=1&take=1", 2, "kitchen.shelf")]
    [InlineData("text=garden", 0, "")]
    [InlineData("text=kitchen&kinds=plain", 0, "")]
    [InlineData("", 0, "")]
    public async Task A_text_finds_the_namespaces_too(string query, int total, string paths)
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"kitchen","description":"Cooking"},{"path":"kitchen.shelf","description":"Cooking books"},{"path":"hall"}]}""", HttpStatusCode.NoContent);

        var found = (await api.Get($"{space}/variables/search?{query}"))["namespaces"]!;

        Assert.Equal(total, (int)found["total"]!);
        Assert.Equal(paths, string.Join(',', found["namespaces"]!.AsArray().Select(static child => (string?)child!["path"])));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_found_namespace_tells_whether_it_runs_on_its_own_grain()
    {
        var space = await api.CreateASpace();
        await api.Put($"{space}/namespaces", """{"namespaces":[{"path":"kitchen"},{"path":"kitchenGarden"}]}""", HttpStatusCode.NoContent);
        await api.Post($"{space}/namespaces/kitchen/move-to-its-own-grain", "", HttpStatusCode.NoContent);
        await api.Post($"{space}/variables", """{"variables":[{"path":"kitchen.temperature","definition":{"kind":"plain","type":{"kind":"float"}}}]}""");

        var found = (await api.Get($"{space}/variables/search?text=kitchen"))["namespaces"]!["namespaces"]!.AsArray();

        Assert.Equal([true, false], found.Select(static child => (bool)child!["runsOnItsOwnGrain"]!));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Tags_are_listed_once_in_order_and_can_be_searched()
    {
        var space = await SpaceWithTheFourVariables();

        JsonAssert.Equal("""{"tags":["a,b","drive","heat"]}""", await api.Get($"{space}/tags"));
        JsonAssert.Equal("""{"tags":["drive"]}""", await api.Get($"{space}/tags?text=RIV"));
        JsonAssert.Equal("""{"tags":["a,b"]}""", await api.Get($"{space}/tags?take=1"));
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("tags?text=")]
    [InlineData("variables/search?text=")]
    [InlineData("variables/search?tags=")]
    public async Task A_searched_text_longer_than_the_limit_is_rejected(string search)
    {
        var space = await api.CreateASpace();

        await api.Get($"{space}/{search}{new string('x', 200)}");
        await api.Get($"{space}/{search}{new string('x', 201)}", HttpStatusCode.BadRequest);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Searching_a_space_that_does_not_exist_answers_not_found() =>
        await api.Get("/api/spaces/nowhere/variables/search", HttpStatusCode.NotFound);

    async Task<string> SpaceWithTheFourVariables()
    {
        var space = await api.CreateASpace();
        JsonNode added = await api.Post($"{space}/variables", FourVariables);
        Assert.NotNull(added);
        return space;
    }
}
