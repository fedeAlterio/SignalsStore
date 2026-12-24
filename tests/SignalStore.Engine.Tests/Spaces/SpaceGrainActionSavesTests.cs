using Microsoft.Extensions.Time.Testing;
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
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Storage;

using static SignalStore.Engine.Tests.Actions.ActionTestKit;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainActionSavesTests
{
    const string AcceptSaveThenCount = "orders.o1.state = \"accepted\"; await Platform.SaveChangesAsync(); orders.o1.count = orders.o1.count + 1;";
    static readonly VariablePath State = VariablePath.ParseOrThrow("orders.o1.state");
    static readonly VariablePath Count = VariablePath.ParseOrThrow("orders.o1.count");

    readonly TestKitSilo _silo = new();
    readonly HeldSpaceStorage _storage = new();
    readonly FakeTimeProvider _clock;

    public SpaceGrainActionSavesTests()
    {
        _clock = _silo.AddAFakeClock();
        _silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        _silo.AddTheSharedScriptCompiler();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_writes_made_before_a_save_are_stored_while_the_action_still_runs()
    {
        var space = await CreateTheSpaceWithTheAction(AcceptSaveThenCount);
        _storage.HoldTheWrites();

        var invoking = space.InvokeActions([Invocation("accept")]).AsTask();
        var stateDuringTheSave = await space.ValueOf(State);
        var countDuringTheSave = await space.ValueOf(Count);
        _storage.ReleaseTheWrites();
        var outcome = Assert.Single(await invoking);

        Assert.Equal(new StringValue("accepted"), stateDuringTheSave);
        Assert.Equal(new FloatValue(0), countDuringTheSave);
        Assert.Equal(new StringValue("accepted"), _storage.SavedState.VariablesByPath[State].Value);
        Assert.Equal(new FloatValue(0), _storage.SavedState.VariablesByPath[Count].Value);
        Assert.Equal(new FloatValue(1), await space.ValueOf(Count));
        Assert.Equal([State, Count], Assert.IsType<ActionApplied>(outcome.Value).Changed);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_changed_before_and_after_a_save_is_reported_once()
    {
        var space = await CreateTheSpaceWithTheAction("orders.o1.count = 1; await Platform.SaveChangesAsync(); orders.o1.count = 2;");

        var outcome = Assert.Single(await space.InvokeActions([Invocation("accept")]));

        Assert.Equal([Count], Assert.IsType<ActionApplied>(outcome.Value).Changed);
        Assert.Equal(new FloatValue(2), await space.ValueOf(Count));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_failure_after_a_save_keeps_what_was_saved_and_cancels_the_later_writes()
    {
        var space = await CreateTheSpaceWithTheAction("orders.o1.state = \"accepted\"; await Platform.SaveChangesAsync(); orders.o1.count = 5; orders.o1.count = 1 / (int)orders.o1.count;");

        var outcome = Assert.Single(await space.InvokeActions([Invocation("accept")]));

        Assert.IsType<ActionFailed>(outcome.Value);
        Assert.Equal(new StringValue("accepted"), await space.ValueOf(State));
        Assert.Equal(new FloatValue(0), await space.ValueOf(Count));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_save_the_storage_refuses_fails_the_call_instead_of_looking_like_a_failure_of_the_script()
    {
        var space = await CreateTheSpaceWithTheAction(AcceptSaveThenCount);
        _storage.FailTheWritesWhile(isUnreachable: true);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => space.InvokeActions([Invocation("accept")]).AsTask());

        Assert.Equal("The grain storage is unreachable.", failure.Message);
        Assert.Equal(new FloatValue(0), await space.ValueOf(Count));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Values_the_storage_refused_are_saved_again_when_the_interval_of_the_policy_ends()
    {
        var space = await CreateTheSpaceWithTheAction(AcceptSaveThenCount);
        await space.SetValuesPersistence(PersistValuesEveryInterval.Create(TimeSpan.FromSeconds(5)));
        _storage.FailTheWritesWhile(isUnreachable: true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => space.InvokeActions([Invocation("accept")]).AsTask());

        _storage.FailTheWritesWhile(isUnreachable: false);
        _clock.Advance(TimeSpan.FromSeconds(5));
        await _silo.FireAllTimersAsync();

        Assert.Equal(new StringValue("accepted"), _storage.SavedState.VariablesByPath[State].Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_save_the_script_does_not_await_still_fails_the_action_when_its_writes_are_not_valid()
    {
        var space = await CreateTheSpaceWithTheAction("orders.o1.count = 1 / 0.0; Platform.SaveChangesAsync(); orders.o1.state = \"accepted\";");

        var outcome = Assert.Single(await space.InvokeActions([Invocation("accept")]));

        Assert.IsType<ActionFailed>(outcome.Value);
        Assert.Equal(new StringValue("new"), await space.ValueOf(State));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_save_the_script_does_not_await_still_fails_the_call_when_the_storage_refuses_it()
    {
        var space = await CreateTheSpaceWithTheAction("orders.o1.count = 1; Platform.SaveChangesAsync();");
        _storage.FailTheWritesWhile(isUnreachable: true);

        await Assert.ThrowsAsync<InvalidOperationException>(() => space.InvokeActions([Invocation("accept")]).AsTask());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_that_ends_with_its_save_is_applied_even_if_a_variable_changed_during_it()
    {
        var space = await CreateTheSpaceWithTheAction("orders.o1.count = 1; await Platform.SaveChangesAsync();");
        _storage.HoldTheWrites();

        var invoking = space.InvokeActions([Invocation("accept")]).AsTask();
        var replacing = space.AddVariables([NewString(Count, "one")], VariableConflictPolicy.Overwrite).AsTask();
        _storage.ReleaseTheWrites();
        var outcome = Assert.Single(await invoking);
        await replacing;

        Assert.IsType<ActionApplied>(outcome.Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_does_not_write_a_variable_that_changed_its_type_during_a_save()
    {
        var space = await CreateTheSpaceWithTheAction(AcceptSaveThenCount);
        _storage.HoldTheWrites();

        var invoking = space.InvokeActions([Invocation("accept")]).AsTask();
        var replacing = space.AddVariables([NewString(Count, "one")], VariableConflictPolicy.Overwrite).AsTask();
        _storage.ReleaseTheWrites();
        var outcome = Assert.Single(await invoking);
        await replacing;

        Assert.Equal("A variable that the action 'accept' writes changed its type while the action was saving.", Assert.IsType<ActionFailed>(outcome.Value).Message);
        Assert.Equal(new StringValue("one"), await space.ValueOf(Count));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_stops_after_a_save_during_which_a_variable_it_writes_became_a_computed()
    {
        var space = await CreateTheSpaceWithTheAction(AcceptSaveThenCount);
        _storage.HoldTheWrites();

        var invoking = space.InvokeActions([Invocation("accept")]).AsTask();
        var replacing = space.AddVariables([NewComputed(Count, new NumericComputedResultShape(new FloatType(), UnspecifiedSemantics.Instance), "7.0")], VariableConflictPolicy.Overwrite).AsTask();
        _storage.ReleaseTheWrites();
        var outcome = Assert.Single(await invoking);
        await replacing;

        Assert.StartsWith("The action 'accept' cannot write 'orders.o1.count'", Assert.IsType<ActionFailed>(outcome.Value).Message);
        Assert.Equal(new FloatValue(7), await space.ValueOf(Count));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_condition_cannot_save()
    {
        var space = await CreateTheSpace();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetAction(NewAction(
            "accept", "orders.o1.count = 1;", [Count], guard: GuardedAction.Create("Platform.SaveChangesAsync(); return true;"))).AsTask());

        Assert.StartsWith("The action 'accept' does not compile: ", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_action_cannot_change_the_tree()
    {
        var space = await CreateTheSpace();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(() => space.SetAction(NewAction("accept", "await Platform.DeleteAsync(\"orders.o1.count\");", [Count])).AsTask());

        Assert.StartsWith("The action 'accept' does not compile: ", rejection.Message);
    }

    async Task<SpaceGrain> CreateTheSpaceWithTheAction(string source)
    {
        var space = await CreateTheSpace();
        await space.SetAction(NewAction("accept", source, [State, Count]));
        return space;
    }

    async Task<SpaceGrain> CreateTheSpace()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
        await space.AddVariables([NewString(State, "new"), NewFloat(Count, 0)], VariableConflictPolicy.Fail);
        return space;
    }
}
