using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainTemporalComputedTests : TestKitBase
{
    const string HotForFiveMinutes = "return Time.HeldFor(\"caldo\", home.stove.temperature > 80, TimeSpan.FromMinutes(5));";

    static readonly Guid SpaceId = Guid.NewGuid();
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.stove.temperature");
    static readonly VariablePath Hot = VariablePath.ParseOrThrow("home.stove.overheated");
    static readonly ComputedResultShape BooleanResult = new NonNumericComputedResultShape(new BooleanType());

    readonly FakeTimeProvider _clock;

    public SpaceGrainTemporalComputedTests()
    {
        _clock = Silo.AddAFakeClock();
        Silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task HeldFor_turns_true_when_its_duration_elapses_without_other_changes()
    {
        var space = await CreateSpaceWithTheHotFlag(temperature: 85);
        var beforeTheDuration = await space.ValueOf(Hot);

        _clock.Advance(TimeSpan.FromMinutes(5));
        await Silo.FireAllTimersAsync();

        Assert.Equal(new BooleanValue(false), beforeTheDuration);
        Assert.Equal(new BooleanValue(true), await space.ValueOf(Hot));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_timer_that_fires_before_the_due_instant_changes_nothing()
    {
        var space = await CreateSpaceWithTheHotFlag(temperature: 85);

        _clock.Advance(TimeSpan.FromMinutes(4));
        await Silo.FireAllTimersAsync();

        Assert.Equal(new BooleanValue(false), await space.ValueOf(Hot));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task HeldFor_restarts_when_the_condition_drops()
    {
        var space = await CreateSpaceWithTheHotFlag(temperature: 85);
        _clock.Advance(TimeSpan.FromMinutes(3));
        await space.WriteNow(Temperature, 70);
        _clock.Advance(TimeSpan.FromMinutes(1));
        await space.WriteNow(Temperature, 90);

        _clock.Advance(TimeSpan.FromMinutes(4));
        await Silo.FireAllTimersAsync();
        var afterFourMinutes = await space.ValueOf(Hot);
        _clock.Advance(TimeSpan.FromMinutes(1));
        await Silo.FireAllTimersAsync();

        Assert.Equal(new BooleanValue(false), afterFourMinutes);
        Assert.Equal(new BooleanValue(true), await space.ValueOf(Hot));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Temporal_slots_survive_reactivation()
    {
        await CreateSpaceWithTheHotFlag(temperature: 85);
        var reactivated = await ReactivateInANewSilo(SpaceId, Silo.SavedSpace(), TimeSpan.FromMinutes(5));

        Assert.Equal(new BooleanValue(true), await reactivated.ValueOf(Hot));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Rate_follows_the_writes()
    {
        var rate = VariablePath.ParseOrThrow("home.stove.speed_heating");
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables([NewFloat(Temperature, 0), NewFloatComputed(rate, "return Time.Rate(\"r\", home.stove.temperature);", Temperature)], VariableConflictPolicy.Fail);

        _clock.Advance(TimeSpan.FromSeconds(10));
        await space.WriteNow(Temperature, 20);

        Assert.Equal(new FloatValue(2), await space.ValueOf(rate));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Integral_adds_each_value_times_the_seconds_it_was_held()
    {
        var energy = VariablePath.ParseOrThrow("home.stove.energy");
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables([NewFloat(Temperature, 0), NewFloatComputed(energy, "return Time.Integral(\"e\", home.stove.temperature);", Temperature)], VariableConflictPolicy.Fail);

        _clock.Advance(TimeSpan.FromSeconds(10));
        await space.WriteNow(Temperature, 20);
        _clock.Advance(TimeSpan.FromSeconds(5));
        await space.WriteNow(Temperature, 0);

        Assert.Equal(new FloatValue(100), await space.ValueOf(energy));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_replaced_computed_keeps_the_slots_its_new_script_still_uses()
    {
        var space = await CreateSpaceWithTheHotFlag(temperature: 85);
        _clock.Advance(TimeSpan.FromMinutes(3));

        await space.AddVariables([NewComputed(Hot, BooleanResult, "return Time.HeldFor(\"caldo\", home.stove.temperature > 80, TimeSpan.FromMinutes(2));", Temperature)], VariableConflictPolicy.Overwrite);

        Assert.Equal(new BooleanValue(true), await space.ValueOf(Hot));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Slots_no_longer_in_the_script_are_dropped()
    {
        var space = await CreateSpaceWithTheHotFlag(temperature: 85);

        await space.AddVariables([NewComputed(Hot, BooleanResult, "return Time.HeldFor(\"stabile\", home.stove.temperature > 80, TimeSpan.FromMinutes(5));", Temperature)], VariableConflictPolicy.Overwrite);

        var savedComputed = Assert.IsType<SavedComputedVariable>(Silo.SavedSpace().VariablesByPath[Hot].Kind.Value);
        Assert.All(savedComputed.TemporalSlots, slot => Assert.StartsWith("stabile", slot.Key));
        Assert.NotEmpty(savedComputed.TemporalSlots);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_temporal_computed_that_can_no_longer_be_evaluated_stops_waking_the_space()
    {
        var space = await CreateSpaceWithTheHotFlag(temperature: 85);
        await space.AddVariables([new NewVariable(Temperature, PlainVariableDefinition.StartingAt(new NonNumericVariableShape(new StringType()), new StringValue("caldo")), "", [])], VariableConflictPolicy.Overwrite);

        _clock.Advance(TimeSpan.FromMinutes(5));
        await Silo.FireAllTimersAsync();

        Assert.Equal(0, Silo.TimerRegistry.NumberOfActiveTimers);
    }

    async Task<SpaceGrain> CreateSpaceWithTheHotFlag(double temperature)
    {
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.AddVariables([NewFloat(Temperature, temperature), NewComputed(Hot, BooleanResult, HotForFiveMinutes, Temperature)], VariableConflictPolicy.Fail);
        return space;
    }
}
