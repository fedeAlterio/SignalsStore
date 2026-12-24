using Orleans.TestKit;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Storage;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class PlatformDeleteTests
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Creator = VariablePath.ParseOrThrow("home.creator");
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    static readonly VariablePath Note = VariablePath.ParseOrThrow("orders.o1.nota");
    static readonly VariablePath SelfDeleting = VariablePath.ParseOrThrow("orders.o1.autodistruzione");
    const string EnsureTheQuantity = "await Platform.EnsureVariableAsync(\"orders.o1.quantita\", new VariableCreationSettings { InitialValue = VariableValue.Float(5) });";

    readonly TestKitSilo _silo = new();
    readonly HeldSpaceStorage _storage = new();
    readonly Guid _spaceId = Guid.NewGuid();

    public PlatformDeleteTests()
    {
        _silo.AddAFakeClock();
        _silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        _silo.AddTheSharedScriptCompiler();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Delete_removes_a_variable_created_by_an_effect()
    {
        var space = await SpaceWithTheCreator("await Platform.DeleteAsync(\"orders.o1.quantita\");");

        await space.WriteNow(Trigger, 1);

        Assert.Empty(await space.GetVariables([Quantity]));
        Assert.Contains(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Delete_namespace_removes_everything_created_by_effects_below_it()
    {
        var space = await SpaceWithTheCreator("await Platform.DeleteNamespaceAsync(\"orders\");");

        await space.WriteNow(Trigger, 1);

        Assert.Empty(await space.GetVariables([Quantity]));
        Assert.DoesNotContain(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" });
        Assert.Equal(new FloatValue(1), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_an_element_of_the_editor_is_rejected()
    {
        var space = await SpaceWithTheCreator("await Platform.DeleteAsync(\"orders.o1.nota\");");
        await space.AddVariables([NewString(Note, "editor")], VariableConflictPolicy.Fail);

        await space.WriteNow(Trigger, 1);

        Assert.Contains("orders.o1.nota", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value).Error);
        Assert.Equal(new StringValue("editor"), await space.ValueOf(Note));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_a_namespace_holding_an_element_of_the_editor_is_rejected_and_changes_nothing()
    {
        var space = await SpaceWithTheCreator("await Platform.DeleteNamespaceAsync(\"orders\");");
        await space.AddVariables([NewString(Note, "editor")], VariableConflictPolicy.Fail);

        await space.WriteNow(Trigger, 1);

        Assert.Contains("orders.o1.nota", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value).Error);
        Assert.Equal(new FloatValue(5), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_a_variable_still_used_is_rejected()
    {
        var space = await SpaceWithTheCreator("await Platform.DeleteAsync(\"orders.o1.quantita\");");
        await space.AddVariables([NewFloatComputed(VariablePath.ParseOrThrow("home.doubled"), "return orders.o1.quantita * 2;", Quantity)], VariableConflictPolicy.Fail);

        await space.WriteNow(Trigger, 1);

        Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value);
        Assert.Equal(new FloatValue(5), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_deletes_itself_cannot_change_the_tree_afterwards()
    {
        var space = await SpaceWithTheCreator("await Platform.EnsureVariableAsync(\"orders.o1.esito\", new VariableCreationSettings { InitialValue = VariableValue.Float(0) }); await Platform.SetEffectAsync(\"orders.o1.autodistruzione\", Functions.autodistruzione());", NewEffectBodyFunction(
            "autodistruzione",
            [WithRole("quantita", FloatValueType, EffectNamespaceVariableRole.Trigger), WithRole("esito", FloatValueType, EffectNamespaceVariableRole.Write)],
            "EffectBody.Create(async () => { await Platform.DeleteAsync(\"orders.o1.autodistruzione\"); await Platform.EnsureNamespaceAsync(\"orders.o9\"); })"));

        await space.WriteNow(Trigger, 1);

        Assert.Empty(await space.GetVariables([SelfDeleting]));
        Assert.DoesNotContain(await space.GetTreeChildren(new TheNamespaceAt(VariablePath.ParseOrThrow("orders"))), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders.o9" });
    }

    async Task<SpaceGrain> SpaceWithTheCreator(string sourceWhenTheCommandIsNotZero, params SpaceFunctionDefinition[] functions)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        foreach (var function in functions)
        {
            await space.SetFunction(function);
        }

        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        var source = $"if (home.command == 0) {{ {EnsureTheQuantity} }} else {{ {sourceWhenTheCommandIsNotZero} }} home.result = home.command;";
        await space.AddVariables([NewEffect(Creator, source, [Trigger], [Result])], VariableConflictPolicy.Fail);
        return space;
    }
}
