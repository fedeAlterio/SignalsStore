using Orleans.TestKit;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Semantics;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Packaging;

using static SignalStore.Engine.Tests.Actions.ActionTestKit;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainActionsTests
{
    const string ConfirmSource = "orders.o1.quantita = quantita; orders.o1.state = \"confermato\";";
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.o1.quantita");
    static readonly VariablePath State = VariablePath.ParseOrThrow("orders.o1.state");
    static readonly VariablePath Approved = VariablePath.ParseOrThrow("orders.o1.approvato");
    static readonly VariablePath DoubledQuantity = VariablePath.ParseOrThrow("orders.o1.doubled");
    static readonly VariablePath Counter = VariablePath.ParseOrThrow("orders.o1.counter");
    static readonly ActionParameter QuantityParameter = Parameter("quantita", ActionParameterType.Float);

    readonly Guid _spaceId = Guid.NewGuid();
    readonly TestKitSilo _silo = new();

    public SpaceGrainActionsTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_that_no_longer_compiles_is_not_compiled_again_on_every_invocation()
    {
        var actionCompiler = new ActionScriptCompiler();
        var space = await CreateASpaceCompilingItsActionsWith(actionCompiler);
        await GiveTheSpaceAnIncrementThatNoLongerCompiles(space);
        var firstOutcome = Assert.Single(await space.InvokeActions([Invocation("aumenta")]));

        actionCompiler.Dispose();
        var secondOutcome = Assert.Single(await space.InvokeActions([Invocation("aumenta")]));

        Assert.IsType<ActionFailed>(firstOutcome.Value);
        Assert.Equal(firstOutcome, secondOutcome);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_that_no_longer_compiles_does_not_block_an_unrelated_function_change()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await GiveTheSpaceAnIncrementThatNoLongerCompiles(space);

        await space.SetFunction(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));

        Assert.Single(await space.GetFunctions());
    }

    [Fact(Timeout = 20_000)]
    public async Task A_set_action_is_listed()
    {
        var space = await CreateTheSpaceWithAnOrder();
        var confirm = NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]);

        await space.SetAction(confirm);

        Assert.Equal([confirm], await space.GetActions());
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_that_writes_a_computed_is_rejected()
    {
        var space = await CreateTheSpaceWithAnOrder();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetAction(NewAction("conferma", "orders.o1.doubled = 1;", [DoubledQuantity])).AsTask());

        Assert.Equal("The action 'conferma' cannot write 'orders.o1.doubled': an action writes only plain variables that are not arrays.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_that_uses_a_missing_variable_is_rejected()
    {
        var space = await CreateTheSpaceWithAnOrder();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], reads: [VariablePath.ParseOrThrow("orders.o9.state")], parameters: [QuantityParameter])).AsTask());

        Assert.Equal("The action 'conferma' uses 'orders.o9.state', which does not exist on the grain of the space: an action cannot use the variables of a namespace that runs on its own grain.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_whose_condition_does_not_compile_is_rejected()
    {
        var space = await CreateTheSpaceWithAnOrder();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetAction(NewAction(
            "conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter], guard: GuardedAction.Create("orders.o1.inesistente"))).AsTask());

        Assert.StartsWith("The action 'conferma' does not compile: ", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_that_awaits_something_other_than_its_platform_is_rejected()
    {
        var space = await CreateTheSpaceWithAnOrder();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetAction(NewAction(
            "conferma", "await System.Threading.Tasks.Task.Yield(); orders.o1.state = \"x\";", [State])).AsTask());

        Assert.StartsWith("The action 'conferma' does not compile: ", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_removed_action_is_not_found()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));

        await space.RemoveAction(ActionName.ParseOrThrow("conferma"));

        Assert.IsType<ActionNotFound>(Assert.Single(await space.InvokeActions([Invocation("conferma")])).Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task Valid_arguments_apply_the_writes_of_the_action()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));

        var outcome = Assert.Single(await space.InvokeActions([Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "7.5" })]));

        Assert.Equal([Quantity, State], Assert.IsType<ActionApplied>(outcome.Value).Changed);
        Assert.Equal(new FloatValue(7.5), await space.ValueOf(Quantity));
        Assert.Equal(new StringValue("confermato"), await space.ValueOf(State));
    }

    [Fact(Timeout = 20_000)]
    public async Task Malformed_arguments_fail_with_a_readable_message()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));

        var outcomes = await space.InvokeActions(
        [
            Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "1", ["colore"] = "\"rosso\"" }),
            Invocation("conferma"),
            Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "{" }),
            Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "\"sette\"" })
        ]);

        Assert.Equal("The action 'conferma' has no parameter 'colore'.", Assert.IsType<ActionFailed>(outcomes[0].Value).Message);
        Assert.Equal("The action 'conferma' needs the argument 'quantita'.", Assert.IsType<ActionFailed>(outcomes[1].Value).Message);
        Assert.StartsWith("The argument 'quantita' of 'conferma' is not valid JSON: ", Assert.IsType<ActionFailed>(outcomes[2].Value).Message);
        Assert.Equal("The argument 'quantita' of 'conferma' must be a Float, received a String.", Assert.IsType<ActionFailed>(outcomes[3].Value).Message);
        Assert.Equal(new FloatValue(1), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_false_condition_rejects_the_invocation_with_its_message_or_the_default_one()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], reads: [Approved], parameters: [QuantityParameter], guard: GuardedAction.Create("orders.o1.approvato", "The order is not approved.")));
        await space.SetAction(NewAction("chiudi", "orders.o1.state = \"chiuso\";", [State], reads: [Approved], guard: GuardedAction.Create("orders.o1.approvato")));

        var outcomes = await space.InvokeActions([Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "3" }), Invocation("chiudi")]);

        Assert.Equal("The order is not approved.", Assert.IsType<ActionRejected>(outcomes[0].Value).Message);
        Assert.Equal("The action 'chiudi' is not allowed now.", Assert.IsType<ActionRejected>(outcomes[1].Value).Message);
        Assert.Equal(new StringValue("nuovo"), await space.ValueOf(State));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_unknown_action_is_not_found()
    {
        var space = await CreateTheSpaceWithAnOrder();

        Assert.IsType<ActionNotFound>(Assert.Single(await space.InvokeActions([Invocation("inesistente")])).Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task Only_the_latest_invocation_of_each_caller_runs_when_the_action_coalesces()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter], coalescing: LatestInvocationPerCaller.Instance));

        var outcomes = await space.InvokeActions(
        [
            Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "2" }, "a"),
            Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "3" }, "a"),
            Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "4" }, "b")
        ]);

        Assert.IsType<ActionSuperseded>(outcomes[0].Value);
        Assert.IsType<ActionApplied>(outcomes[1].Value);
        Assert.IsType<ActionApplied>(outcomes[2].Value);
        Assert.Equal(new FloatValue(4), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_write_that_cannot_be_converted_cancels_every_write_of_the_action()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", "orders.o1.state = \"confermato\"; orders.o1.quantita = quantita / 0.0;", [State, Quantity], parameters: [QuantityParameter]));

        var outcome = Assert.Single(await space.InvokeActions([Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "3" })]));

        Assert.IsType<ActionFailed>(outcome.Value);
        Assert.Equal(new StringValue("nuovo"), await space.ValueOf(State));
        Assert.Equal(new FloatValue(1), await space.ValueOf(Quantity));
    }

    [Fact(Timeout = 20_000)]
    public async Task The_writes_of_an_action_are_saved_when_the_policy_saves_every_change()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetValuesPersistence(PersistValuesOnEveryChange.Instance);
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));

        await space.InvokeActions([Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "9" })]);

        Assert.Equal(new FloatValue(9), _silo.SavedSpace().VariablesByPath[Quantity].Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_survives_the_reactivation_of_the_space()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));

        var reactivated = await ReactivateInANewSilo(_spaceId, _silo.SavedSpace());
        var outcome = Assert.Single(await reactivated.InvokeActions([Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "5" })]));

        Assert.IsType<ActionApplied>(outcome.Value);
        Assert.Equal(new FloatValue(5), await reactivated.ValueOf(Quantity));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_function_change_that_breaks_an_action_is_rejected()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetFunction(NewScalarFunction("twice", "value * 2", Required("value", FloatValueType)));
        await space.SetAction(NewAction("conferma", "orders.o1.quantita = Functions.twice(quantita);", [Quantity], parameters: [QuantityParameter]));

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.RemoveFunction(Named("twice")).AsTask());

        Assert.StartsWith("'conferma' would no longer compile: ", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_variable_an_action_uses_cannot_be_removed()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.RemoveVariables([State]).AsTask());

        Assert.Equal("'orders.o1.state' cannot be removed: the action 'conferma' uses it.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_action_whose_written_variable_became_a_computed_fails_without_writing()
    {
        var space = await CreateTheSpaceWithAnOrder();
        await space.SetAction(NewAction("conferma", ConfirmSource, [Quantity, State], parameters: [QuantityParameter]));
        await space.AddVariables([NewComputed(State, new NonNumericComputedResultShape(new StringType()), "\"calcolato\"")], VariableConflictPolicy.Overwrite);

        var outcome = Assert.Single(await space.InvokeActions([Invocation("conferma", new Dictionary<string, string> { ["quantita"] = "3" })]));

        Assert.Equal("The action 'conferma' cannot write 'orders.o1.state': an action writes only plain variables that are not arrays.", Assert.IsType<ActionFailed>(outcome.Value).Message);
        Assert.Equal(new FloatValue(1), await space.ValueOf(Quantity));
    }

    static async Task GiveTheSpaceAnIncrementThatNoLongerCompiles(SpaceGrain space)
    {
        await space.AddVariables([NewFloat(Counter, 0)], VariableConflictPolicy.Fail);
        await space.SetAction(NewAction("aumenta", "orders.o1.counter = orders.o1.counter + 1;", [Counter]));
        await space.AddVariables([NewBoolean(Counter, false)], VariableConflictPolicy.Overwrite);
    }

    async Task<SpaceGrain> CreateASpaceCompilingItsActionsWith(ActionScriptCompiler actionCompiler)
    {
        var silo = new TestKitSilo();
        silo.AddAFakeClock();
        silo.AddPersistentState(SpaceGrain.StateName, SignalStoreGrainStorage.Name, new SpaceGrainState());
        silo.AddScriptCompilation(new ComputedScriptCompiler(), new EffectScriptCompiler(), new InMemoryScriptPackageStore(), new SpaceFunctionCatalogCompiler(), actionCompiler);
        return await AddAnOrderTo(await silo.CreateGrainAsync<SpaceGrain>(_spaceId));
    }

    async Task<SpaceGrain> CreateTheSpaceWithAnOrder() =>
        await AddAnOrderTo(await _silo.CreateGrainAsync<SpaceGrain>(_spaceId));

    static async Task<SpaceGrain> AddAnOrderTo(SpaceGrain space)
    {
        await space.AddVariables(
        [
            NewFloat(Quantity, 1), NewString(State, "nuovo"), NewBoolean(Approved, false),
            NewComputed(DoubledQuantity, new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance), "orders.o1.quantita * 2", Quantity)
        ], VariableConflictPolicy.Fail);
        return space;
    }
}
