using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Storage;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class PlatformEnsureTests
{
    static readonly VariablePath Trigger = VariablePath.ParseOrThrow("home.command");
    static readonly VariablePath Result = VariablePath.ParseOrThrow("home.result");
    static readonly VariablePath Creator = VariablePath.ParseOrThrow("home.creator");
    static readonly VariablePath Orders = VariablePath.ParseOrThrow("orders");
    static readonly VariablePath Order = VariablePath.ParseOrThrow("orders.o1");
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    const string EnsureTheOrder = "await Platform.EnsureNamespaceAsync(\"orders.o1\", new NamespaceCreationSettings { Description = \"first order\" }); home.result = home.command;";
    const string EnsureTheQuantity = "await Platform.EnsureVariableAsync(\"orders.o1.quantita\", new VariableCreationSettings { InitialValue = VariableValue.Float(5) }); home.result = home.command;";

    readonly TestKitSilo _silo = new();
    readonly HeldSpaceStorage _storage = new();
    readonly Guid _spaceId = Guid.NewGuid();

    public PlatformEnsureTests()
    {
        _silo.AddAFakeClock();
        _silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        _silo.AddTheSharedScriptCompiler();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Ensure_namespace_creates_it_once()
    {
        var space = await SpaceWithTheCreator(EnsureTheOrder);

        await space.WriteNow(Trigger, 1);

        var definition = Assert.IsType<NamespaceInTheTree>(Assert.Single(await space.GetTreeChildren(new TheNamespaceAt(Orders))).Value).Definition;
        Assert.Equal(Order, definition.Path);
        Assert.Equal("first order", definition.Description);
        Assert.Equal(2, await space.RunCountOf(Creator));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Ensure_variable_creates_a_plain_variable_with_its_start_value()
    {
        var space = await SpaceWithTheCreator("await Platform.EnsureVariableAsync(\"orders.o1.quantita\", new VariableCreationSettings { InitialValue = VariableValue.Integer(5), Description = \"pieces\" }); home.result = 1;");

        Assert.Equal(new IntegerValue(5), await space.ValueOf(Quantity));
        Assert.Equal("pieces", (await space.SnapshotOf(Quantity)).Metadata.Description);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Ensure_variable_with_the_same_shape_keeps_the_current_value()
    {
        var space = await SpaceWithTheCreator(EnsureTheQuantity);
        await space.WriteNow(Quantity, 7);

        await space.WriteNow(Trigger, 1);

        Assert.Equal(new FloatValue(7), await space.ValueOf(Quantity));
        Assert.Equal(new FloatValue(1), await space.ValueOf(Result));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Ensure_variable_with_another_shape_replaces_one_created_by_an_effect()
    {
        var space = await SpaceWithTheCreator("await Platform.EnsureVariableAsync(\"orders.o1.quantita\", new VariableCreationSettings { InitialValue = home.command == 0 ? VariableValue.Float(5) : VariableValue.String(\"molti\") }); home.result = home.command;");

        await space.WriteNow(Trigger, 1);

        Assert.Equal(new StringValue("molti"), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_cannot_replace_an_element_of_the_editor()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0), NewString(Quantity, "editor")], VariableConflictPolicy.Fail);

        await space.AddVariables([NewEffect(Creator, EnsureTheQuantity, [Trigger], [Result])], VariableConflictPolicy.Fail);

        Assert.Contains("orders.o1.quantita", Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value).Error);
        Assert.Equal(new StringValue("editor"), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Elements_created_by_an_effect_remember_the_effect()
    {
        var space = await SpaceWithTheCreator(EnsureTheQuantity);

        var createdByTheCreator = new CreatedByAnEffect(Creator.ToString());
        Assert.Equal(createdByTheCreator, Assert.IsType<CreatedByAnEffect>((await space.SnapshotOf(Quantity)).Metadata.Provenance.Value));
        var orders = Assert.IsType<NamespaceInTheTree>(Assert.Single(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" }).Value).Definition;
        Assert.Equal(createdByTheCreator, Assert.IsType<CreatedByAnEffect>(orders.Provenance.Value));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_run_whose_effect_was_replaced_cannot_change_the_tree()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Creator, "await Platform.SaveChangesAsync(); " + EnsureTheOrder, [Trigger], [Result], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        _storage.HoldTheWrites();

        var writing = space.WriteNow(Trigger, 1).AsTask();
        var replacing = space.AddVariables([NewEffect(Creator, "home.result = 2;", [Trigger], [Result])], VariableConflictPolicy.Overwrite).AsTask();
        _storage.ReleaseTheWrites();
        await Task.WhenAll(writing, replacing);

        Assert.DoesNotContain(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_run_that_does_not_await_cannot_change_the_tree()
    {
        var space = await SpaceWithTheCreator("Platform.EnsureNamespaceAsync(\"orders.o1\"); home.result = 1;");

        Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value);
        Assert.DoesNotContain(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_policy_chosen_for_a_namespace_on_the_grain_of_its_parent_fails_the_run()
    {
        var space = await SpaceWithTheCreator("await Platform.EnsureNamespaceAsync(\"orders.o1\", new NamespaceCreationSettings { ValuesPersistence = ValuesPersistence.OnEveryChange() }); home.result = 1;");

        var failure = Assert.IsType<EvaluationFailed>((await space.LastRunOf(Creator)).Value);

        Assert.Contains("grain of its parent", failure.ToString());
        Assert.DoesNotContain(await space.GetTreeChildren(TheSpaceRoot.Instance), child => child.Value is NamespaceInTheTree { Definition.Path.Text: "orders" });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Changes_made_by_an_effect_survive_a_reactivation()
    {
        await SpaceWithTheCreator(EnsureTheQuantity);

        var reactivated = await ReactivateInANewSilo(_spaceId, _storage.SavedState);

        Assert.Equal(new FloatValue(5), await reactivated.ValueOf(Quantity));
        Assert.Single(await reactivated.GetTreeChildren(new TheNamespaceAt(Orders)));
    }

    async Task<SpaceGrain> SpaceWithTheCreator(string source)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Trigger, 0), NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(Creator, source, [Trigger], [Result])], VariableConflictPolicy.Fail);
        return space;
    }
}
