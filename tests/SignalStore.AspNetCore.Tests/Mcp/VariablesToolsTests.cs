namespace SignalStore.AspNetCore.Tests.Mcp;

[Collection(SignalStoreApiCollection.Name)]
public sealed class VariablesToolsTests(SignalStoreApiForTests api)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_agent_adds_variables_writes_them_and_reads_them_back()
    {
        var agent = await api.CreateASpaceForAnAgent();

        var added = await agent.Call("add_variables", """
            {"variables":[
              {"path":"room1.temperature","type":{"kind":"float"},"semantics":{"kind":"gauge","unit":"Cel"},"startValue":20,"description":"Oven","tags":["oven"]},
              {"path":"room1.state","type":{"kind":"stringUnion","allowedValues":["idle","running"]}}]}
            """);
        var written = await agent.Call("write_values", """{"values":[{"path":"room1.temperature","value":85.5},{"path":"room1.state","value":"unknown"}]}""");
        var read = await agent.Call("get_variables", """{"paths":["room1.temperature","room1.missing"]}""");

        Assert.Equal("Added 2, replaced 0, skipped 0.", (string?)added["outcome"]);
        Assert.Equal("written", (string?)written["outcomes"]![0]!["kind"]);
        Assert.Equal("rejected", (string?)written["outcomes"]![1]!["kind"]);
        var variable = Assert.Single(read["variables"]!.AsArray())!;
        Assert.Equal(85.5, (double)variable["value"]!);
        Assert.Equal("Oven", (string?)variable["description"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Ranges_and_namespaces_multiply_the_variables()
    {
        var agent = await api.CreateASpaceForAnAgent();

        await agent.Call("add_variables", """{"variables":[{"path":"sensor{1..3}","type":{"kind":"float"}}],"namespaces":["villa{1..2}.room{8..9}"]}""");
        var names = await agent.Call("search_variable_names", """{"text":"villa2.room9","order":"path"}""");

        JsonAssert.Equal("""{"total":3,"paths":["villa2.room9.sensor1","villa2.room9.sensor2","villa2.room9.sensor3"],"namespaces":{"total":1,"namespaces":[{"path":"villa2.room9","description":"","runsOnItsOwnGrain":false}]}}""", names);
        Assert.Equal(12, (int)(await agent.Call("search_variable_names"))["total"]!);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_answer_that_is_cut_says_so()
    {
        var agent = await api.CreateASpaceForAnAgent();

        var added = await agent.Call("add_variables", """{"variables":[{"path":"sensor{1..21}","type":{"kind":"float"}}]}""");

        Assert.Equal(20, added["firstVariables"]!.AsArray().Count);
        Assert.Contains("first 20 of 21", (string?)added["outcome"]);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("sensor{1..999999999}", "area{1..999999999}", "5000")]
    [InlineData("sensor{5..1}", "area1", "{5..1}")]
    [InlineData("sensor{1..2", "area1", "sensor{1..2")]
    [InlineData("sensor{1..99999999999999999999}", "area1", "sensor{1..99999999999999999999}")]
    public async Task A_wrong_range_is_rejected_without_expanding_it(string path, string namespacePath, string reason)
    {
        var agent = await api.CreateASpaceForAnAgent();

        var rejection = await agent.CallThatIsRejected("add_variables", $$$"""{"variables":[{"path":"{{{path}}}","type":{"kind":"float"}}],"namespaces":["{{{namespacePath}}}"]}""");

        Assert.Contains(reason, rejection);
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData("""{"path":"room1.a","type":{"kind":"nothing"}}""", "nothing")]
    [InlineData("""{"path":"room1.a","type":{}}""", "kind")]
    [InlineData("""{"path":"Room1.a","type":{"kind":"float"}}""", "Room1.a")]
    [InlineData("""{"path":"room1.a","type":{"kind":"float"},"startValue":"hot"}""", "start value")]
    public async Task A_wrong_argument_is_explained_to_the_agent(string variable, string reason)
    {
        var agent = await api.CreateASpaceForAnAgent();

        var rejection = await agent.CallThatIsRejected("add_variables", $$"""{"variables":[{{variable}}]}""");

        Assert.Contains(reason, rejection);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_variable_answers_with_its_value_and_keeps_its_description_when_it_is_set_again()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"room1.count","type":{"kind":"integer"},"startValue":4}]}""");

        var set = await agent.Call("set_computed_variable", ComputedTimes(2, """, "description":"Pairs", "tags":["demo"]"""));
        var setAgain = await agent.Call("set_computed_variable", ComputedTimes(3, ""));

        Assert.Equal(8, (int)set["firstVariables"]![0]!["value"]!);
        Assert.Equal(12, (int)setAgain["firstVariables"]![0]!["value"]!);
        Assert.Equal("Pairs", (string?)setAgain["firstVariables"]![0]!["description"]);
        Assert.Equal("""["demo"]""", setAgain["firstVariables"]![0]!["tags"]!.ToJsonString());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_script_can_be_checked_without_saving_it()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"room1.count","type":{"kind":"integer"},"startValue":4}]}""");

        var valid = await agent.Call("set_computed_variable", ComputedTimes(2, """, "onlyCheck":true"""));
        var rejection = await agent.CallThatIsRejected("set_computed_variable", """{"path":"room1.wrong","onlyCheck":true,"script":{"kind":"inline","type":{"kind":"integer"},"source":"room1.missing"}}""");
        var names = await agent.Call("search_variable_names");

        Assert.Contains("Nothing was saved", (string?)valid["outcome"]);
        Assert.Contains("missing", rejection);
        Assert.Equal(1, (int)names["total"]!);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_plain_variable_is_not_replaced_by_a_computed_one_by_mistake()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"room1.count","type":{"kind":"integer"}},{"path":"room1.double","type":{"kind":"integer"}}]}""");

        var rejection = await agent.CallThatIsRejected("set_computed_variable", ComputedTimes(2, ""));

        Assert.Contains("room1.double", rejection);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_and_a_cron_job_are_set()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"room1.temperature","type":{"kind":"float"},"startValue":90},{"path":"room1.alarm","type":{"kind":"boolean"}}]}""");

        await agent.Call("set_effect_variable", """{"path":"room1.watch","script":{"kind":"inline","source":"room1.alarm = room1.temperature > 80;","dependsOn":["room1.temperature"]}}""");
        await agent.Call("set_cron_job_variable", """{"path":"morning.start","expression":"0 6 * * *","namespaces":["villa{1..2}"]}""");
        var read = await agent.Call("get_variables", """{"paths":["room1.alarm","villa2.morning.start"]}""");

        Assert.True((bool)read["variables"]![0]!["value"]!);
        Assert.Equal("0 6 * * *", (string?)read["variables"]![1]!["definition"]!["expression"]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_inline_script_for_many_namespaces_is_refused_and_a_function_is_suggested()
    {
        var agent = await api.CreateASpaceForAnAgent();

        var rejection = await agent.CallThatIsRejected("set_computed_variable", """{"path":"double","namespaces":["room1","room2"],"script":{"kind":"inline","type":{"kind":"integer"},"source":"1"}}""");

        Assert.Contains("set_function", rejection);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_function_is_applied_to_many_namespaces()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"count","type":{"kind":"integer"},"startValue":4}],"namespaces":["room{1..3}"]}""");
        await agent.CallForAText("set_function", """
            {"name":"Times","definition":{"kind":"computedBody","parameters":[{"name":"factor","type":{"kind":"integer"}}],"resultType":{"kind":"integer"},
             "namespaceVariables":[{"path":"count","type":{"kind":"integer"}}],"body":"ComputedBody.Create(() => Platform.This.Variables.count * factor)"}}
            """);

        var set = await agent.Call("set_computed_variable", """{"path":"scaled","namespaces":["room{1..3}"],"script":{"kind":"function","name":"Times","arguments":[5]}}""");

        Assert.Equal([20, 20, 20], set["firstVariables"]!.AsArray().Select(static variable => (int)variable!["value"]!));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Descriptions_and_tags_change_one_without_the_other()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"a","type":{"kind":"float"},"description":"Old","tags":["kept"]},{"path":"b","type":{"kind":"float"},"description":"Kept","tags":["old"]}]}""");

        await agent.CallForAText("change_variable_metadata", """{"changes":[{"path":"a","description":"New"},{"path":"b","tags":[]}]}""");
        var read = await agent.Call("get_variables", """{"paths":["a","b"]}""");
        var missing = await agent.CallThatIsRejected("change_variable_metadata", """{"changes":[{"path":"nowhere","description":"New"}]}""");

        Assert.Equal(("New", """["kept"]"""), ((string?)read["variables"]![0]!["description"], read["variables"]![0]!["tags"]!.ToJsonString()));
        Assert.Equal(("Kept", "[]"), ((string?)read["variables"]![1]!["description"], read["variables"]![1]!["tags"]!.ToJsonString()));
        Assert.Contains("nowhere", missing);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Variables_are_listed_by_filter_reset_and_removed()
    {
        var agent = await api.CreateASpaceForAnAgent();
        await agent.Call("add_variables", """{"variables":[{"path":"a","type":{"kind":"integer"},"startValue":1,"tags":["first"]},{"path":"b","type":{"kind":"integer"}}]}""");
        await agent.Call("write_values", """{"values":[{"path":"a","value":9}]}""");

        await agent.CallForAText("reset_variables", """{"paths":["a"]}""");
        var listed = await agent.Call("list_variables", """{"tags":["first"],"kinds":["plain"],"types":["integer"]}""");
        var tags = await agent.Call("list_tags");
        await agent.CallForAText("remove_variables", """{"paths":["a"]}""");
        var left = await agent.Call("search_variable_names");

        Assert.Equal(1, (int)Assert.Single(listed["variables"]!.AsArray())!["value"]!);
        JsonAssert.Equal("""{"tags":["first"]}""", tags);
        JsonAssert.Equal("""{"total":1,"paths":["b"],"namespaces":{"total":0,"namespaces":[]}}""", left);
    }

    static string ComputedTimes(int factor, string more) =>
        $$"""{"path":"room1.double","script":{"kind":"inline","type":{"kind":"integer"},"source":"room1.count * {{factor}}"}{{more}}}""";
}
