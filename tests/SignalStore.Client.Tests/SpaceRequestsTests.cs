using System.Net;
using System.Text.Json;
using SignalStore.AspNetCore.Tests;
using SignalStore.Client.Values;
using SignalStore.Client.Variables;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.MathTypes;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Search;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Values;
using SignalStore.HttpContracts.Actions.Dtos;
using SignalStore.HttpContracts.Functions.Dtos;
using SignalStore.HttpContracts.Persistence.Dtos;
using SignalStore.HttpContracts.Tree.Dtos;
using SignalStore.HttpContracts.Values.Dtos;
using SignalStore.HttpContracts.Variables.Definitions.Dtos;
using SignalStore.HttpContracts.Variables.Dtos;

namespace SignalStore.Client.Tests;

[Collection(ClientCollection.Name)]
public sealed class SpaceRequestsTests(ClientForTests api)
{
    static readonly VariablePath Temperature = ClientForTests.TemperaturePath;
    static readonly VariablePath Orders = VariablePath.ParseOrThrow("orders");
    static readonly VariablePath FirstOrder = VariablePath.ParseOrThrow("orders.first");

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_space_is_created_listed_and_deleted()
    {
        var space = await api.CreateASpace();

        Assert.Contains(await api.Client.ListSpacesAsync(CancellationToken.None), listed => listed.Name == space.Name);
        await api.Client.DeleteSpaceAsync(space.Name, CancellationToken.None);

        Assert.DoesNotContain(await api.Client.ListSpacesAsync(CancellationToken.None), listed => listed.Name == space.Name);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_units_are_listed() =>
        Assert.Contains(await api.Client.ListUnitsAsync(CancellationToken.None), static unit => unit.Code == "kWh");

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_written_value_is_read_with_its_type()
    {
        var space = await api.CreateASpaceWithATemperatureOf(21.5);

        var variable = Assert.Single(await space.ReadVariablesAsync([Temperature], CancellationToken.None));

        Assert.Equal(21.5, variable.Value.Deserialize<double>());
        Assert.Equal("Oven", variable.Description);
        Assert.Equal(new PlainDefinitionJson(new FloatType()).Type, Assert.IsType<PlainDefinitionJson>(variable.Definition).Type);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_null_inside_a_json_variable_is_read_as_null()
    {
        var space = await api.CreateASpace();
        var note = VariablePath.ParseOrThrow("note");

        await space.WriteValuesAsync([ValueToWrite.Create<string?>(note, null, createAs: new JsonType())], CancellationToken.None);

        Assert.Null(Assert.Single(await space.ReadVariablesAsync([note], CancellationToken.None)).Value.Deserialize<double?>());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_vector_is_written_and_read_as_a_vector()
    {
        var space = await api.CreateASpace();
        var position = VariablePath.ParseOrThrow("position");

        var outcome = Assert.Single(await space.WriteValuesAsync([ValueToWrite.Create(position, new Vector3D(1, 2, 3), createAs: new Vector3DType())], CancellationToken.None));

        Assert.IsType<WrittenJson>(outcome);
        Assert.Equal(new Vector3D(1, 2, 3), Assert.Single(await space.ReadVariablesAsync([position], CancellationToken.None)).Value.Deserialize<Vector3D>());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_refused_write_says_why()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);

        var outcome = await space.WriteValueAsync(Temperature, "warm", CancellationToken.None);

        Assert.NotEmpty(Assert.IsType<RejectedWriteJson>(outcome).Reason);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_filter_of_a_search_reaches_the_server()
    {
        var space = await api.CreateASpace();
        var plain = new PlainDefinitionJson(new FloatType());
        var computed = new ComputedDefinitionJson(new InlineComputedScriptJson(new FloatType(), "1.0"));
        await space.AddVariablesAsync(
            new NewVariablesJson(
            [
                new NewVariableJson(VariablePath.ParseOrThrow("temp.second"), plain, Tags: ["oven"]),
                new NewVariableJson(VariablePath.ParseOrThrow("temp.first"), plain, Tags: ["oven"]),
                new NewVariableJson(VariablePath.ParseOrThrow("temp.otherKind"), computed, Tags: ["oven"]),
                new NewVariableJson(VariablePath.ParseOrThrow("temp.otherType"), new PlainDefinitionJson(new StringType()), Tags: ["oven"]),
                new NewVariableJson(VariablePath.ParseOrThrow("temp.otherTag"), plain, Tags: ["ovens"]),
                new NewVariableJson(VariablePath.ParseOrThrow("pressure"), plain, Tags: ["oven"])
            ]),
            CancellationToken.None);
        var query = new VariablesPageQuery { Text = "temp", Kinds = [VariableKindName.Plain], Types = ["float"], Tags = ["oven"], Order = VariableOrder.Path };

        var page = await space.SearchVariablesAsync(query, CancellationToken.None);
        var second = await space.SearchVariablesAsync(query with { Skip = 1, Take = 1 }, CancellationToken.None);

        Assert.Equal(["temp.first", "temp.second"], page.Variables.Select(static variable => variable.Path.Text));
        Assert.Equal((2, "temp.second"), (second.Total, Assert.Single(second.Variables).Path.Text));
        Assert.Equal(["oven", "ovens"], await space.SearchTagsAsync("ov", cancellationToken: CancellationToken.None));
        Assert.Equal(["oven"], await space.SearchTagsAsync("ov", take: 1, CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_searched_text_with_reserved_characters_arrives_as_it_is()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        await space.AddVariablesAsync(new NewVariablesJson([new NewVariableJson(VariablePath.ParseOrThrow("other"), new PlainDefinitionJson(new FloatType()), "50% ", ["a"])]), CancellationToken.None);
        await space.ChangeMetadataAsync([new VariableMetadataJson(Temperature, "50% & più", ["a&b"])], CancellationToken.None);

        var byText = await space.SearchVariablesAsync(new VariablesPageQuery { Text = "50% & più" }, CancellationToken.None);
        var byTag = await space.SearchVariablesAsync(new VariablesPageQuery { Tags = ["a&b"] }, CancellationToken.None);

        Assert.Equal(Temperature, Assert.Single(byText.Variables).Path);
        Assert.Equal(Temperature, Assert.Single(byTag.Variables).Path);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_adds_nothing()
    {
        var space = await api.CreateASpace();

        var checkedVariables = await space.CheckVariablesWithoutAddingThemAsync(new NewVariablesJson([ClientForTests.Temperature]), CancellationToken.None);

        Assert.Equal(Temperature, Assert.Single(checkedVariables).Path);
        Assert.Empty(await space.ReadVariablesAsync([Temperature], CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Variables_are_reset_and_removed()
    {
        var space = await api.CreateASpaceWithATemperatureOf(9);

        await space.ResetVariablesAsync([Temperature], CancellationToken.None);
        Assert.Equal(0, Assert.Single(await space.ReadVariablesAsync([Temperature], CancellationToken.None)).Value.Deserialize<double>());
        await space.RemoveVariablesAsync([Temperature], CancellationToken.None);

        Assert.Empty(await space.ReadVariablesAsync([Temperature], CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Namespaces_are_set_read_and_removed()
    {
        var space = await api.CreateASpace();
        await space.SetNamespacesAsync([new NewNamespaceJson(Orders, "Orders"), new NewNamespaceJson(FirstOrder)], CancellationToken.None);

        Assert.Equal("Orders", Assert.Single((await space.ReadChildrenOfTheRootAsync(CancellationToken.None)).Namespaces).Description);
        Assert.Equal(FirstOrder, Assert.Single((await space.ReadChildrenOfAsync(Orders, CancellationToken.None)).Namespaces).Path);
        await space.RemoveNamespacesAsync([Orders], CancellationToken.None);

        Assert.Empty((await space.ReadChildrenOfTheRootAsync(CancellationToken.None)).Namespaces);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_moves_to_its_own_grain_and_back()
    {
        var space = await api.CreateASpace();
        await space.SetNamespacesAsync([new NewNamespaceJson(Orders)], CancellationToken.None);

        await space.MoveNamespaceToItsOwnGrainAsync(Orders, CancellationToken.None);
        Assert.Equal(["orders"], await api.NamespacesOnTheirOwnGrainOf(space));
        await space.BringNamespaceBackToItsParentGrainAsync(Orders, CancellationToken.None);

        Assert.Empty(await api.NamespacesOnTheirOwnGrainOf(space));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_new_child_of_a_namespace_runs_on_its_own_grain_when_asked()
    {
        var space = await api.CreateASpace();
        await space.SetNamespacesAsync([new NewNamespaceJson(Orders)], CancellationToken.None);

        await space.LetEveryChildOfTheNamespaceRunOnItsOwnGrainAsync(Orders, CancellationToken.None);
        await space.SetNamespacesAsync([new NewNamespaceJson(FirstOrder)], CancellationToken.None);

        Assert.Contains("orders.first", await api.NamespacesOnTheirOwnGrainOf(space));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_values_persistence_of_a_namespace_is_chosen_and_given_back()
    {
        var space = await api.CreateASpace();
        await space.SetNamespacesAsync([new NewNamespaceJson(Orders)], CancellationToken.None);
        await space.MoveNamespaceToItsOwnGrainAsync(Orders, CancellationToken.None);
        await space.SetValuesPersistenceOfTheSpaceAsync(new EveryIntervalJson(TimeSpan.FromMinutes(2)), CancellationToken.None);

        await space.SetValuesPersistenceOfAsync(Orders, new OnEveryChangeJson(), CancellationToken.None);
        Assert.Equal(new ValuesPersistenceInUseJson(new OnEveryChangeJson(), Orders), await space.ReadValuesPersistenceOfAsync(Orders, CancellationToken.None));
        await space.LetTheNamespaceFollowTheValuesPersistenceAboveItAsync(Orders, CancellationToken.None);

        Assert.Equal(await space.ReadValuesPersistenceOfTheSpaceAsync(CancellationToken.None), await space.ReadValuesPersistenceOfAsync(Orders, CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_is_set_invoked_and_removed()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        var heat = ActionName.ParseOrThrow("heat");
        await space.SetActionAsync(heat, new ActionDefinitionJson("room1.temperature = degrees;", Parameters: [new ActionParameterJson(ActionParameterName.ParseOrThrow("degrees"), ActionParameterType.Float)]), CancellationToken.None);

        var outcomes = await space.InvokeActionsAsync([new ActionInvocationJson(heat, new Dictionary<string, JsonElement> { ["degrees"] = JsonSerializer.SerializeToElement(80.5) })], CancellationToken.None);

        Assert.Equal([Temperature], Assert.IsType<ActionAppliedJson>(Assert.Single(outcomes)).Changed);
        Assert.Equal(heat, Assert.Single(await space.ListActionsAsync(CancellationToken.None)).Name);
        await space.RemoveActionAsync(heat, CancellationToken.None);
        Assert.Empty(await space.ListActionsAsync(CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_function_in_use_answers_a_warning()
    {
        var space = await api.CreateASpaceWithATemperatureOf(1);
        var isHot = FunctionName.ParseOrThrow("IsHot");
        var change = await space.SetFunctionAsync(isHot, new ComputedBodyFunctionJson([], new BooleanType(), [new NamespaceVariableJson(VariablePath.ParseOrThrow("temperature"), new FloatType())], "ComputedBody.Create(() => Platform.This.Variables.temperature > 50)"), CancellationToken.None);
        Assert.Null(change.Warning);
        await space.AddVariablesAsync(new NewVariablesJson([new NewVariableJson(VariablePath.ParseOrThrow("room1.hot"), new ComputedDefinitionJson(new ComputedFunctionScriptJson(isHot, [])))]), CancellationToken.None);

        Assert.Equal(isHot, Assert.Single(await space.ListFunctionsAsync(CancellationToken.None)).Name);
        var removal = await space.RemoveFunctionAsync(isHot, CancellationToken.None);

        Assert.Contains("room1.hot", removal.Warning);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_rejected_request_throws_the_reason_of_the_server()
    {
        var missing = api.Client.AsSignalStoreSpace(SpaceName.ParseOrThrow("missing"));

        var rejection = await Assert.ThrowsAsync<SignalStoreRequestException>(async () => await missing.ListActionsAsync(CancellationToken.None));

        Assert.Equal(HttpStatusCode.NotFound, rejection.StatusCode);
        Assert.Contains("missing", rejection.Message);
    }
}
