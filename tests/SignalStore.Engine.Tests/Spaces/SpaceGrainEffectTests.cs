using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;

using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainEffectTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Doubled = VariablePath.ParseOrThrow("home.oven.doubled");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("home.oven.copy");
    static readonly VariablePath Alarm = VariablePath.ParseOrThrow("home.oven.alarm");
    static readonly VariablePath RaiseAlarm = VariablePath.ParseOrThrow("home.oven.alzaallarme");
    const string RaiseTheAlarmAboveTwoHundred = "home.oven.alarm = home.oven.temperature > 200;";

    readonly TestKitSilo _silo = new();
    readonly Guid _spaceId = Guid.NewGuid();

    public SpaceGrainEffectTests()
    {
        _silo.AddAFakeClock();
        _silo.AddAnEmptySavedSpace();
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_that_runs_immediately_runs_when_it_is_added()
    {
        var space = await CreateTheSpace(Temperature, 250);

        await space.AddVariables([NewEffect(RaiseAlarm, RaiseTheAlarmAboveTwoHundred, [Temperature], [Alarm])], VariableConflictPolicy.Fail);

        Assert.Equal(new BooleanValue(true), await space.ValueOf(Alarm));
        Assert.Equal(1, await space.RunCountOf(RaiseAlarm));
        Assert.IsType<EvaluationSucceeded>((await space.LastRunOf(RaiseAlarm)).Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_that_waits_for_the_first_change_runs_only_after_a_dependency_changes()
    {
        var space = await CreateTheSpace(Temperature, 250);

        await space.AddVariables([NewEffect(RaiseAlarm, RaiseTheAlarmAboveTwoHundred, [Temperature], [Alarm], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        Assert.Equal(new BooleanValue(false), await space.ValueOf(Alarm));
        Assert.Equal(0, await space.RunCountOf(RaiseAlarm));

        await space.WriteNow(Temperature, 260);

        Assert.Equal(new BooleanValue(true), await space.ValueOf(Alarm));
        Assert.Equal(1, await space.RunCountOf(RaiseAlarm));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_runs_again_on_a_change_but_not_on_a_write_of_the_same_value()
    {
        var space = await CreateTheSpaceWithTheAlarmEffect(150);

        await space.WriteNow(Temperature, 150);
        Assert.Equal(1, await space.RunCountOf(RaiseAlarm));

        await space.WriteNow(Temperature, 210);
        Assert.Equal(2, await space.RunCountOf(RaiseAlarm));
        Assert.Equal(new BooleanValue(true), await space.ValueOf(Alarm));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_run_that_fails_keeps_the_written_values_and_the_run_count_and_records_the_error()
    {
        var space = await CreateTheSpace(Temperature, 250);
        await space.AddVariables([NewEffect(RaiseAlarm, "home.oven.alarm = home.oven.temperature > 200; home.oven.copy = 1 / (int)(home.oven.temperature - 300);", [Temperature], [Alarm, Copy])], VariableConflictPolicy.Fail);
        Assert.Equal(1, await space.RunCountOf(RaiseAlarm));

        await space.WriteNow(Temperature, 300);

        Assert.Equal(1, await space.RunCountOf(RaiseAlarm));
        Assert.Contains("zero", Assert.IsType<EvaluationFailed>((await space.LastRunOf(RaiseAlarm)).Value).Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(Timeout = 20_000)]
    public async Task A_reactivated_effect_does_not_run_again_when_nothing_changed()
    {
        await CreateTheSpaceWithTheAlarmEffect(250);

        var reactivated = await ReactivateInANewSilo(_spaceId, _silo.SavedSpace());

        Assert.Equal(1, await reactivated.RunCountOf(RaiseAlarm));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_reactivated_effect_runs_when_a_dependency_changed_since_its_last_run()
    {
        await CreateTheSpaceWithTheAlarmEffect(150);
        var saved = _silo.SavedSpace();
        var changedWhileAsleep = saved with
        {
            VariablesByPath = saved.VariablesByPath.SetItem(Temperature, saved.VariablesByPath[Temperature] with { Value = new FloatValue(260) })
        };

        var reactivated = await ReactivateInANewSilo(_spaceId, changedWhileAsleep);

        Assert.Equal(2, await reactivated.RunCountOf(RaiseAlarm));
        Assert.Equal(new BooleanValue(true), await reactivated.ValueOf(Alarm));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_reads_a_computed_after_it_is_recomputed()
    {
        var space = await CreateTheSpace(Temperature, 1);
        await space.AddVariables(
            [
                NewFloatComputed(Doubled, "return home.oven.temperature * 2;", Temperature),
                NewEffect(RaiseAlarm, "home.oven.copy = home.oven.doubled;", [Temperature], [Copy], reads: [Doubled])
            ],
            VariableConflictPolicy.Fail);

        await space.WriteNow(Temperature, 5);

        Assert.Equal(new FloatValue(10), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task A_client_cannot_write_an_effect()
    {
        var space = await CreateTheSpaceWithTheAlarmEffect(150);

        var result = await space.WriteValues([new ValueWrite(RaiseAlarm, new EffectRunsValue(NoEffectRunYet.Instance), MeasuredNow.Instance)]);

        Assert.IsType<RejectedWrite>(Assert.Single(result.OutcomesInWriteOrder).Value);
    }

    async Task<SpaceGrain> CreateTheSpace(VariablePath temperature, double startTemperature)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(temperature, startTemperature), NewBoolean(Alarm, false), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        return space;
    }

    async Task<SpaceGrain> CreateTheSpaceWithTheAlarmEffect(double startTemperature)
    {
        var space = await CreateTheSpace(Temperature, startTemperature);
        await space.AddVariables([NewEffect(RaiseAlarm, RaiseTheAlarmAboveTwoHundred, [Temperature], [Alarm])], VariableConflictPolicy.Fail);
        return space;
    }
}
