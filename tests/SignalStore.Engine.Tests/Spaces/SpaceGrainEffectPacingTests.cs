using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Storage;

using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainEffectPacingTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("home.oven.copy");
    static readonly VariablePath CopyTheTemperature = VariablePath.ParseOrThrow("home.oven.copytemperature");
    static readonly VariablePath SecondCopy = VariablePath.ParseOrThrow("home.oven.secondcopy");
    static readonly VariablePath CopyTheTemperatureLater = VariablePath.ParseOrThrow("home.oven.copiatemperaturadopo");
    static readonly TimeSpan Window = TimeSpan.FromSeconds(5);
    const string CopyTheTemperatureSource = "home.oven.copy = home.oven.temperature;";

    readonly TestKitSilo _silo = new();
    readonly FakeTimeProvider _clock;
    readonly Guid _spaceId = Guid.NewGuid();

    public SpaceGrainEffectPacingTests()
    {
        _clock = _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task A_leading_throttle_runs_at_the_first_change_and_drops_the_changes_inside_the_window()
    {
        var space = await CreateTheSpaceWithAPacedEffect(ThrottledEffect.Create(Window, ThrottleEdges.Leading));

        await space.WriteNow(Temperature, 30);
        await space.WriteNow(Temperature, 40);
        await AdvanceAndFireTheTimers(Window);
        await space.WriteNow(Temperature, 50);

        Assert.Equal(2, await space.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(50), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_trailing_throttle_runs_once_at_the_end_of_the_window_with_the_latest_values()
    {
        var space = await CreateTheSpaceWithAPacedEffect(ThrottledEffect.Create(Window, ThrottleEdges.Trailing));

        await space.WriteNow(Temperature, 30);
        await space.WriteNow(Temperature, 40);
        var runsInsideTheWindow = await space.RunCountOf(CopyTheTemperature);
        await AdvanceAndFireTheTimers(Window);

        Assert.Equal(0, runsInsideTheWindow);
        Assert.Equal(1, await space.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(40), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_leading_and_trailing_throttle_runs_at_the_first_change_and_again_at_the_end_of_the_window()
    {
        var space = await CreateTheSpaceWithAPacedEffect(ThrottledEffect.Create(Window, ThrottleEdges.LeadingAndTrailing));

        await space.WriteNow(Temperature, 30);
        await space.WriteNow(Temperature, 40);
        await AdvanceAndFireTheTimers(Window);

        Assert.Equal(2, await space.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(40), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_debounced_effect_waits_for_a_quiet_window_after_the_last_change()
    {
        var space = await CreateTheSpaceWithAPacedEffect(DebouncedEffect.Create(Window));

        await space.WriteNow(Temperature, 30);
        _clock.Advance(TimeSpan.FromSeconds(3));
        await space.WriteNow(Temperature, 40);
        await AdvanceAndFireTheTimers(TimeSpan.FromSeconds(3));
        var runsBeforeTheQuietWindow = await space.RunCountOf(CopyTheTemperature);
        await AdvanceAndFireTheTimers(TimeSpan.FromSeconds(2));

        Assert.Equal(0, runsBeforeTheQuietWindow);
        Assert.Equal(1, await space.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(40), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_debounced_effect_does_not_run_when_the_values_come_back_to_those_of_its_last_run()
    {
        var space = await CreateTheSpaceWithAPacedEffect(DebouncedEffect.Create(Window));

        await space.WriteNow(Temperature, 30);
        await space.WriteNow(Temperature, 20);
        await AdvanceAndFireTheTimers(Window);
        await space.TickTheWakeUpReminder();

        Assert.Equal(0, await space.RunCountOf(CopyTheTemperature));
        Assert.Null(await _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_that_waits_again_and_again_between_two_ticks_registers_the_wake_up_once()
    {
        var space = await CreateTheSpaceWithAPacedEffect(DebouncedEffect.Create(Window));
        await space.WriteNow(Temperature, 25);
        var registeredByTheFirstWait = await _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name);

        foreach (var temperature in new double[] { 30, 40, 50 })
        {
            await space.WriteNow(Temperature, temperature);
            await AdvanceAndFireTheTimers(Window);
        }

        Assert.Equal(3, await space.RunCountOf(CopyTheTemperature));
        Assert.NotNull(registeredByTheFirstWait);
        Assert.Same(registeredByTheFirstWait, await _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_that_waits_again_after_the_wake_up_was_removed_registers_it_again()
    {
        var space = await CreateTheSpaceWithAPacedEffect(DebouncedEffect.Create(Window));
        await space.WriteNow(Temperature, 30);
        await AdvanceAndFireTheTimers(Window);
        await space.TickTheWakeUpReminder();
        var afterTheTick = await _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name);

        await space.WriteNow(Temperature, 40);

        Assert.Null(afterTheTick);
        Assert.NotNull(await _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_saved_deadline_is_kept_after_the_reactivation_and_the_missed_run_happens_there()
    {
        var space = await CreateTheSpaceWithAPacedEffect(ThrottledEffect.Create(Window, ThrottleEdges.Trailing));
        await space.SetValuesPersistence(PersistValuesOnEveryChange.Instance);
        await space.WriteNow(Temperature, 30);

        var awakeSilo = new TestKitSilo();
        var awakeClock = awakeSilo.AddAFakeClock();
        awakeClock.Advance(TimeSpan.FromSeconds(2));
        awakeSilo.AddASavedSpace(_silo.SavedSpace());
        var awake = await awakeSilo.CreateGrainAsync<SpaceGrain>(_spaceId);
        var runsAtTheReactivation = await awake.RunCountOf(CopyTheTemperature);
        awakeClock.Advance(TimeSpan.FromSeconds(3));
        await awakeSilo.FireAllTimersAsync();

        Assert.Equal(0, runsAtTheReactivation);
        Assert.Equal(1, await awake.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(30), await awake.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_paced_effect_that_writes_its_own_dependency_settles()
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(CopyTheTemperature, "home.oven.temperature = Math.Min(home.oven.temperature, 200);", [Temperature], [Temperature], start: EffectStartAtTheFirstChange.Instance, pacing: DebouncedEffect.Create(Window))], VariableConflictPolicy.Fail);

        await space.WriteNow(Temperature, 250);
        for (var quietWindow = 0; quietWindow < 4; quietWindow++)
        {
            await AdvanceAndFireTheTimers(Window);
        }

        Assert.Equal(new FloatValue(200), await space.ValueOf(Temperature));
        Assert.Equal(2, await space.RunCountOf(CopyTheTemperature));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_save_that_fails_at_one_deadline_does_not_lose_the_later_deadlines()
    {
        var storage = new HeldSpaceStorage();
        var silo = new TestKitSilo();
        var clock = silo.AddAFakeClock();
        silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, storage);
        silo.AddTheSharedScriptCompiler();
        var space = await silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.SetValuesPersistence(PersistValuesOnEveryChange.Instance);
        await space.AddVariables([NewFloat(Temperature, 20), NewFloat(Copy, 0), NewFloat(SecondCopy, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables(
        [
            NewEffect(CopyTheTemperature, CopyTheTemperatureSource, [Temperature], [Copy], start: EffectStartAtTheFirstChange.Instance, pacing: DebouncedEffect.Create(Window)),
            NewEffect(CopyTheTemperatureLater, "home.oven.secondcopy = home.oven.temperature;", [Temperature], [SecondCopy], start: EffectStartAtTheFirstChange.Instance, pacing: DebouncedEffect.Create(Window * 2))
        ], VariableConflictPolicy.Fail);
        await space.WriteNow(Temperature, 30);

        storage.FailTheWritesWhile(isUnreachable: true);
        clock.Advance(Window);
        await Record.ExceptionAsync(silo.FireAllTimersAsync);
        storage.FailTheWritesWhile(isUnreachable: false);
        clock.Advance(Window);
        await silo.FireAllTimersAsync();

        Assert.Equal(new FloatValue(30), await space.ValueOf(SecondCopy));
    }

    async Task<SpaceGrain> CreateTheSpaceWithAPacedEffect(EffectPacing pacing)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Temperature, 20), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        await space.AddVariables([NewEffect(CopyTheTemperature, CopyTheTemperatureSource, [Temperature], [Copy], start: EffectStartAtTheFirstChange.Instance, pacing: pacing)], VariableConflictPolicy.Fail);
        return space;
    }

    async Task AdvanceAndFireTheTimers(TimeSpan by)
    {
        _clock.Advance(by);
        await _silo.FireAllTimersAsync();
    }
}
