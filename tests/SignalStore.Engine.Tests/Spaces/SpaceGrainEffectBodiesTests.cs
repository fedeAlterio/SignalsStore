using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Functions.FunctionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainEffectBodiesTests
{
    static readonly VariableValueType BooleanValueType = new BooleanType();
    static readonly EffectBodyFunctionDefinition Labelling = (EffectBodyFunctionDefinition)NewEffectBodyFunction(
        "laundry",
        [
            WithRole("state", StringValueType, EffectNamespaceVariableRole.Trigger),
            WithRole("code", StringValueType, EffectNamespaceVariableRole.Read),
            WithRole("label", StringValueType, EffectNamespaceVariableRole.Write)
        ],
        "EffectBody.Create(async () => { Platform.This.Variables.label = prefisso + Platform.This.Variables.code + \":\" + Platform.This.Variables.state; })",
        Optional("prefisso", StringValueType, new StringValue("parcel-"))).Value!;

    readonly Guid _spaceId = Guid.NewGuid();
    readonly TestKitSilo _silo = new();
    readonly FakeTimeProvider _clock;

    public SpaceGrainEffectBodiesTests()
    {
        _clock = _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task The_same_body_bound_in_two_namespaces_writes_the_variables_of_each()
    {
        var space = await CreateTheSpaceWithTwoOrders();

        await space.AddVariables([BoundLabelling("orders.o1.laundry"), BoundLabelling("orders.o2.laundry", arguments: [new StringValue("spedizione-")])], VariableConflictPolicy.Fail);
        await space.WriteTextNow(Path("orders.o1.state"), "pronto");

        Assert.Equal(new StringValue("parcel-A1:pronto"), await space.ValueOf(Path("orders.o1.label")));
        Assert.Equal(new StringValue("spedizione-A2:nuovo"), await space.ValueOf(Path("orders.o2.label")));
        Assert.Equal(2, await space.RunCountOf(Path("orders.o1.laundry")));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_asynchronous_body_saves_its_writes_and_goes_on_after_the_save()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        var raiseAndCopy = (EffectBodyFunctionDefinition)NewEffectBodyFunction(
            "alarmandcopy",
            [
                WithRole("temperature", FloatValueType, EffectNamespaceVariableRole.Trigger),
                WithRole("alarm", BooleanValueType, EffectNamespaceVariableRole.Write),
                WithRole("copy", FloatValueType, EffectNamespaceVariableRole.Write)
            ],
            "EffectBody.Create(async () => { Platform.This.Variables.alarm = true; await Platform.SaveChangesAsync(); Platform.This.Variables.copy = Platform.This.Variables.temperature; })").Value!;
        await space.SetFunction(raiseAndCopy);
        await space.AddVariables([NewFloat(Path("home.oven.temperature"), 250), NewBoolean(Path("home.oven.alarm"), false), NewFloat(Path("home.oven.copy"), 0)], VariableConflictPolicy.Fail);

        await space.AddVariables([Bound(raiseAndCopy, "home.oven.check")], VariableConflictPolicy.Fail);

        Assert.Equal(new BooleanValue(true), await space.ValueOf(Path("home.oven.alarm")));
        Assert.Equal(new FloatValue(250), await space.ValueOf(Path("home.oven.copy")));
        Assert.Equal(1, await space.RunCountOf(Path("home.oven.check")));
        Assert.Equal(new BooleanValue(true), _silo.SavedSpace().VariablesByPath[Path("home.oven.alarm")].Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_body_that_writes_a_variable_it_only_reads_does_not_compile()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        var writesWhatItReads = NewEffectBodyFunction(
            "scrittura",
            [WithRole("state", StringValueType, EffectNamespaceVariableRole.Trigger), WithRole("code", StringValueType, EffectNamespaceVariableRole.Read), WithRole("label", StringValueType, EffectNamespaceVariableRole.Write)],
            "EffectBody.Create(async () => { Platform.This.Variables.code = Platform.This.Variables.state; })");

        await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetFunction(writesWhatItReads).AsTask());
    }

    [Fact(Timeout = 20_000)]
    public async Task A_bound_body_follows_its_pacing_and_its_start()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        var window = TimeSpan.FromSeconds(5);

        await space.AddVariables([BoundLabelling("orders.o1.laundry", EffectStartAtTheFirstChange.Instance, ThrottledEffect.Create(window, ThrottleEdges.Trailing))], VariableConflictPolicy.Fail);
        await space.WriteTextNow(Path("orders.o1.state"), "pronto");
        await space.WriteTextNow(Path("orders.o1.state"), "spedito");
        var runsInsideTheWindow = await space.RunCountOf(Path("orders.o1.laundry"));
        _clock.Advance(window);
        await _silo.FireAllTimersAsync();

        Assert.Equal(0, runsInsideTheWindow);
        Assert.Equal(1, await space.RunCountOf(Path("orders.o1.laundry")));
        Assert.Equal(new StringValue("parcel-A1:spedito"), await space.ValueOf(Path("orders.o1.label")));
    }

    [Fact]
    public void A_body_that_writes_what_triggers_it_needs_a_pacing()
    {
        var counting = (EffectBodyFunctionDefinition)NewEffectBodyFunction(
            "count",
            [WithRole("counter", FloatValueType, EffectNamespaceVariableRole.TriggerAndWrite)],
            "EffectBody.Create(async () => { Platform.This.Variables.counter = Platform.This.Variables.counter + 1; })").Value!;

        var rejection = Assert.Throws<SignalStoreValidationException>(() => EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create(counting, []), ImmediateEffectStart.Instance, UnpacedEffect.Instance));

        Assert.Equal("The effect writes its dependency 'counter': only a paced effect may do that, otherwise it would run forever.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_namespace_without_a_variable_of_the_body_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([NewString(Path("orders.o3.state"), "nuovo"), NewString(Path("orders.o3.code"), "A3")], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundLabelling("orders.o3.laundry")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'orders.o3.laundry' uses 'orders.o3.label', which does not exist.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_namespace_variable_of_another_type_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([NewString(Path("orders.o3.state"), "nuovo"), NewFloat(Path("orders.o3.code"), 3), NewString(Path("orders.o3.label"), "")], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundLabelling("orders.o3.laundry")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'orders.o3.laundry': 'orders.o3.code' is a Float, but the function 'laundry' declares it as a String.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_body_that_would_write_a_computed_of_its_namespace_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([NewString(Path("orders.o3.state"), "nuovo"), NewString(Path("orders.o3.code"), "A3"), NewComputed(Path("orders.o3.label"), new NonNumericComputedResultShape(new StringType()), "orders.o3.code", Path("orders.o3.code"))], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundLabelling("orders.o3.laundry")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'orders.o3.laundry' cannot write 'orders.o3.label': an effect writes only plain variables, never itself.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_built_from_another_version_of_the_function_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        var olderBinding = BoundLabelling("orders.o1.laundry");
        await space.SetFunction(NewEffectBodyFunction(
            "laundry",
            [WithRole("state", StringValueType, EffectNamespaceVariableRole.Trigger), WithRole("label", StringValueType, EffectNamespaceVariableRole.Write)],
            "EffectBody.Create(async () => { Platform.This.Variables.label = Platform.This.Variables.state; })"));

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([olderBinding], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'orders.o1.laundry' was built from another version of the function 'laundry': build it again from the function.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_bound_to_a_body_at_the_root_is_rejected()
    {
        var space = await CreateTheSpaceWithTwoOrders();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.AddVariables([BoundLabelling("check")], VariableConflictPolicy.Fail).AsTask());

        Assert.Equal("'check' is bound to a function body, so it needs a namespace: its path must have a parent.", rejection.Message);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_reactivated_space_runs_the_bound_body_again()
    {
        var space = await CreateTheSpaceWithTwoOrders();
        await space.AddVariables([BoundLabelling("orders.o1.laundry")], VariableConflictPolicy.Fail);

        var reactivated = await ReactivateInANewSilo(_spaceId, _silo.SavedSpace());
        await reactivated.WriteTextNow(Path("orders.o1.state"), "chiuso");

        Assert.Equal(new StringValue("parcel-A1:chiuso"), await reactivated.ValueOf(Path("orders.o1.label")));
    }

    async Task<SpaceGrain> CreateTheSpaceWithTwoOrders()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetFunction(Labelling);
        await space.AddVariables(
        [
            NewString(Path("orders.o1.state"), "nuovo"), NewString(Path("orders.o1.code"), "A1"), NewString(Path("orders.o1.label"), ""),
            NewString(Path("orders.o2.state"), "nuovo"), NewString(Path("orders.o2.code"), "A2"), NewString(Path("orders.o2.label"), "")
        ], VariableConflictPolicy.Fail);
        return space;
    }

    static NewVariable BoundLabelling(string path, EffectStart? start = null, EffectPacing? pacing = null, IReadOnlyList<VariableValue>? arguments = null) =>
        Bound(Labelling, path, start, pacing, arguments);

    static NewVariable Bound(EffectBodyFunctionDefinition function, string path, EffectStart? start = null, EffectPacing? pacing = null, IReadOnlyList<VariableValue>? arguments = null) =>
        new(Path(path), EffectVariableDefinition.Create(EffectFunctionBodyBinding.Create(function, arguments ?? []), start ?? ImmediateEffectStart.Instance, pacing ?? UnpacedEffect.Instance), "", []);

    static VariablePath Path(string path) => VariablePath.ParseOrThrow(path);
}
