using Orleans.TestKit;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class EffectTreeChangeOrderTests
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Cleaned = VariablePath.ParseOrThrow("home.clean");
    static readonly VariablePath Idle = VariablePath.ParseOrThrow("home.fermo");
    static readonly VariablePath Creator = VariablePath.ParseOrThrow("home.creator");
    static readonly VariablePath Cleaner = VariablePath.ParseOrThrow("home.pulitore");
    static readonly VariablePath Keeper = VariablePath.ParseOrThrow("home.custode");
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("orders.o1.copy");
    static readonly VariablePath Copier = VariablePath.ParseOrThrow("orders.o1.copiatore");
    static readonly VariablePath Signal = VariablePath.ParseOrThrow("spia");

    readonly TestKitSilo _silo = new();

    public EffectTreeChangeOrderTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_deleted_by_another_effect_while_it_is_being_set_stops_running()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.SetFunction(CopyingFunction("Platform.This.Variables.copy = Platform.This.Variables.quantita;"));
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0), NewFloat(Cleaned, 0), NewFloat(Idle, 0), NewFloat(Quantity, 3), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables(
        [
            NewEffect(Creator, "if (home.command != 0) { await Platform.SetEffectAsync(\"orders.o1.copiatore\", Functions.copy()); } home.result = home.command;", [Trigger], [Result]),
            NewEffect(Cleaner, "if (Platform.Exists(\"orders.o1.copiatore\")) { await Platform.DeleteAsync(\"orders.o1.copiatore\"); home.clean = 1; }", [Idle], [Cleaned])
        ], VariableConflictPolicy.Fail);

        await space.WriteNow(Trigger, 1);
        await space.WriteNow(Quantity, 9);

        Assert.Empty(await space.GetVariables([Copier]));
        Assert.NotEqual(new FloatValue(9), await space.ValueOf(Copy));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_recreates_a_variable_waits_for_the_removal_of_its_namespace_to_end()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Keeper, "if (!Platform.Exists(\"orders.o1.quantita\")) { await Platform.EnsureVariableAsync(\"orders.o1.quantita\", new VariableCreationSettings { InitialValue = VariableValue.Float(1) }); } home.result = home.command;", [Trigger], [Result])], VariableConflictPolicy.Fail);

        await space.RemoveNamespaces([VariablePath.ParseOrThrow("orders")]);

        Assert.Single(await space.GetVariables([Quantity]));
        Assert.Contains(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" });
        Assert.Contains(await space.GetTreeChildren(new TheNamespaceAt(VariablePath.ParseOrThrow("orders"))), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders.o1" });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_bound_to_a_body_follows_the_paths_its_new_code_checks()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        var copying = CopyingFunction("Platform.This.Variables.copy = Platform.This.Variables.quantita;");
        await space.SetFunction(copying);
        await space.AddVariables([NewFloat(Quantity, 3), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([new NewVariable(Copier, EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create((EffectBodyFunctionDefinition)copying.Value!, []), ImmediateEffectStart.Instance, UnpacedEffect.Instance), "", [])], VariableConflictPolicy.Fail);

        await space.SetFunction(CopyingFunction("Platform.This.Variables.copy = Platform.Exists(\"spia\") ? 100 : Platform.This.Variables.quantita;"));
        await space.SetNamespaces([new NewNamespace(Signal, "")]);

        Assert.Equal(new FloatValue(100), await space.ValueOf(Copy));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_checks_a_path_and_waits_for_the_first_change_does_not_run_when_it_is_added()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Trigger, 5), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Keeper, "home.result = Platform.Exists(\"spia\") ? 100 : home.command;", [Trigger], [Result], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        Assert.Equal(0, await space.RunCountOf(Keeper));

        await space.WriteNow(Trigger, 6);
        Assert.Equal(new FloatValue(6), await space.ValueOf(Result));
        Assert.Equal(1, await space.RunCountOf(Keeper));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_waits_for_the_first_change_runs_when_the_path_it_checks_appears()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewFloat(Trigger, 5), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Keeper, "home.result = Platform.Exists(\"spia\") ? 100 : home.command;", [Trigger], [Result], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);

        await space.SetNamespaces([new NewNamespace(Signal, "")]);

        Assert.Equal(new FloatValue(100), await space.ValueOf(Result));
        Assert.Equal(1, await space.RunCountOf(Keeper));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_waits_for_the_first_change_does_not_run_when_the_new_code_of_its_body_checks_another_path()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        var copying = CopyingFunction("Platform.This.Variables.copy = Platform.Exists(\"spia\") ? 100 : Platform.This.Variables.quantita;");
        await space.SetFunction(copying);
        await space.AddVariables([NewFloat(Quantity, 3), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([new NewVariable(Copier, EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create((EffectBodyFunctionDefinition)copying.Value!, []), EffectStartAtTheFirstChange.Instance, UnpacedEffect.Instance), "", [])], VariableConflictPolicy.Fail);

        await space.SetFunction(CopyingFunction("Platform.This.Variables.copy = Platform.Exists(\"spia\") || Platform.Exists(\"orders\") ? 100 : Platform.This.Variables.quantita;"));
        Assert.Equal(0, await space.RunCountOf(Copier));
        await space.SetFunction(CopyingFunction("Platform.This.Variables.copy = Platform.Exists(\"orders\") ? 100 : Platform.This.Variables.quantita;"));
        Assert.Equal(0, await space.RunCountOf(Copier));

        await space.WriteNow(Quantity, 4);
        Assert.Equal(1, await space.RunCountOf(Copier));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_checks_a_path_does_not_run_again_when_its_space_wakes_up()
    {
        var spaceId = Guid.NewGuid();
        var space = await _silo.CreateGrainAsync<SpaceGrain>(spaceId);
        await space.AddVariables([NewFloat(Trigger, 5), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Keeper, "home.result = Platform.Exists(\"spia\") ? 100 : home.command;", [Trigger], [Result], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);

        var reactivated = await ReactivateInANewSilo(spaceId, _silo.SavedSpace());
        Assert.Equal(0, await reactivated.RunCountOf(Keeper));

        await reactivated.WriteNow(Trigger, 6);
        Assert.Equal(1, await reactivated.RunCountOf(Keeper));
    }

    static SpaceFunctionDefinition CopyingFunction(string statement) => NewEffectBodyFunction(
        "copy",
        [WithRole("quantita", FloatValueType, EffectNamespaceVariableRole.Trigger), WithRole("copy", FloatValueType, EffectNamespaceVariableRole.Write)],
        $"EffectBody.Create(async () => {{ {statement} }})");
}
