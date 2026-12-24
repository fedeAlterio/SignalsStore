using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.Packaging;

using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainAsyncEffectTests
{
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly VariablePath Copy = VariablePath.ParseOrThrow("home.oven.copy");
    static readonly VariablePath Alarm = VariablePath.ParseOrThrow("home.oven.alarm");
    static readonly VariablePath CopyTheTemperature = VariablePath.ParseOrThrow("home.oven.copytemperature");
    const string RaiseTheAlarmSaveThenCopy = "home.oven.alarm = true; await Platform.SaveChangesAsync(); home.oven.copy = home.oven.temperature;";

    readonly TestKitSilo _silo = new();
    readonly HeldSpaceStorage _storage = new();
    readonly Guid _spaceId = Guid.NewGuid();

    public SpaceGrainAsyncEffectTests()
    {
        _silo.AddAFakeClock();
        _silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        _silo.AddTheSharedScriptCompiler();
    }

    [Fact(Timeout = 20_000)]
    public async Task An_asynchronous_effect_applies_the_writes_it_saves_and_the_ones_it_makes_afterwards()
    {
        var space = await CreateTheSpace(250);

        await space.AddVariables([NewEffect(CopyTheTemperature, RaiseTheAlarmSaveThenCopy, [Temperature], [Alarm, Copy])], VariableConflictPolicy.Fail);

        Assert.Equal(new BooleanValue(true), await space.ValueOf(Alarm));
        Assert.Equal(new FloatValue(250), await space.ValueOf(Copy));
        Assert.Equal(1, await space.RunCountOf(CopyTheTemperature));
        Assert.Equal(new BooleanValue(true), _storage.SavedState.VariablesByPath[Alarm].Value);
    }

    [Fact(Timeout = 20_000)]
    public async Task Changes_during_an_asynchronous_run_lead_to_one_more_run_with_the_latest_values()
    {
        var space = await CreateTheSpaceWithAnEffectThatWaits(250, RaiseTheAlarmSaveThenCopy);
        _storage.HoldTheWrites();

        var writes = new[] { space.WriteNow(Temperature, 260).AsTask(), space.WriteNow(Temperature, 270).AsTask(), space.WriteNow(Temperature, 280).AsTask() };
        _storage.ReleaseTheWrites();
        await Task.WhenAll(writes);

        Assert.Equal(2, await space.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(280), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_effect_removed_during_its_asynchronous_run_writes_nothing_more()
    {
        var space = await CreateTheSpaceWithAnEffectThatWaits(250, "await Platform.SaveChangesAsync(); home.oven.copy = 99;");
        _storage.HoldTheWrites();

        var writing = space.WriteNow(Temperature, 260).AsTask();
        var removing = space.RemoveVariables([CopyTheTemperature]).AsTask();
        _storage.ReleaseTheWrites();
        await Task.WhenAll(writing, removing);

        Assert.Equal(new FloatValue(0), await space.ValueOf(Copy));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_asynchronous_run_keeps_its_compiled_script_while_it_runs_even_after_its_effect_is_removed()
    {
        var effectCompilerThatKeepsNothingIdle = new EffectScriptCompiler(maximumIdleCachedCompilations: 0);
        var silo = new TestKitSilo();
        silo.AddAFakeClock();
        silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        silo.AddScriptCompilation(new ComputedScriptCompiler(), effectCompilerThatKeepsNothingIdle, new InMemoryScriptPackageStore());
        var space = await silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Temperature, 250), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        const string WaitThenCopy = "await Platform.SaveChangesAsync(); home.oven.copy = 99;";
        await space.AddVariables([NewEffect(CopyTheTemperature, WaitThenCopy, [Temperature], [Copy], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        _storage.HoldTheWrites();

        var writing = space.WriteNow(Temperature, 260).AsTask();
        var removing = space.RemoveVariables([CopyTheTemperature]).AsTask();
        var compiledWhileTheRunWaits = effectCompilerThatKeepsNothingIdle.TryLeaseTheCompiled(new EffectScriptCompilationRequest(WaitThenCopy, [Temperature, Copy], [typeof(double), typeof(double)], [Copy], SpaceFunctionSignatures.None));
        _storage.ReleaseTheWrites();
        await Task.WhenAll(writing, removing);

        Assert.NotNull(compiledWhileTheRunWaits);
        compiledWhileTheRunWaits.Dispose();
    }

    [Fact(Timeout = 20_000)]
    public async Task An_asynchronous_effect_that_fails_does_not_keep_the_space_awake()
    {
        var space = await CreateTheSpace(300);

        await space.AddVariables([NewEffect(CopyTheTemperature, "await Platform.SaveChangesAsync(); home.oven.copy = 1 / (int)(home.oven.temperature - 300);", [Temperature], [Copy])], VariableConflictPolicy.Fail);

        await space.TickTheWakeUpReminder();

        Assert.IsType<EvaluationFailed>((await space.LastRunOf(CopyTheTemperature)).Value);
        Assert.Null(await WakeUpReminderOf(space));
    }

    [Fact(Timeout = 20_000)]
    public async Task An_asynchronous_run_cut_by_the_deactivation_keeps_the_space_awake_and_runs_again_when_it_wakes_up()
    {
        var space = await CreateTheSpaceWithAnEffectThatWaits(250, RaiseTheAlarmSaveThenCopy);
        _storage.HoldTheWrites();

        var writing = space.WriteNow(Temperature, 260).AsTask();
        Assert.NotNull(await WakeUpReminderOf(space));
        var deactivating = _silo.DeactivateAsync(space);
        _storage.ReleaseTheWrites();
        await Task.WhenAll(writing, deactivating);

        Assert.NotNull(await WakeUpReminderOf(space));
        var awake = await ReactivateInANewSilo(_spaceId, _storage.SavedState);
        Assert.Equal(1, await awake.RunCountOf(CopyTheTemperature));
        Assert.Equal(new FloatValue(260), await awake.ValueOf(Copy));
    }

    async Task<SpaceGrain> CreateTheSpace(double startTemperature)
    {
        var space = await _silo.CreateGrainAsync<SpaceGrain>(_spaceId);
        await space.AddVariables([NewFloat(Temperature, startTemperature), NewBoolean(Alarm, false), NewFloat(Copy, 0)], VariableConflictPolicy.Fail);
        return space;
    }

    async Task<SpaceGrain> CreateTheSpaceWithAnEffectThatWaits(double startTemperature, string source)
    {
        var space = await CreateTheSpace(startTemperature);
        await space.AddVariables([NewEffect(CopyTheTemperature, source, [Temperature], [Alarm, Copy], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);
        return space;
    }

    Task<IGrainReminder?> WakeUpReminderOf(SpaceGrain space) =>
        _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name);
}
