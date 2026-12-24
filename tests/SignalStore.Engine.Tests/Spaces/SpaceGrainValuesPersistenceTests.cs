using Microsoft.Extensions.Time.Testing;
using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Spaces;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class SpaceGrainValuesPersistenceTests : TestKitBase
{
    static readonly VariablePath Setpoint = VariablePath.ParseOrThrow("home.oven.setpoint");
    static readonly VariablePath Temperature = VariablePath.ParseOrThrow("home.oven.temperature");
    static readonly Guid SpaceId = Guid.NewGuid();

    readonly FakeTimeProvider _clock;

    public SpaceGrainValuesPersistenceTests()
    {
        _clock = Silo.AddAFakeClock();
        Silo.AddTheSharedScriptCompiler();
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task With_every_change_each_write_is_saved_immediately()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesOnEveryChange.Instance);

        await space.WriteNow(Setpoint, 11);
        await space.WriteNow(Setpoint, 12);

        Assert.Equal(new FloatValue(12), SavedSetpoint());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task With_every_interval_writes_are_saved_once_when_the_interval_elapses()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesEveryInterval.Create(TimeSpan.FromMinutes(1)));
        var savesBefore = SaveCount();

        await space.WriteNow(Setpoint, 11);
        await space.WriteNow(Setpoint, 12);
        var savedBeforeTheInterval = SavedSetpoint();
        _clock.Advance(TimeSpan.FromMinutes(1));
        await Silo.FireAllTimersAsync();

        Assert.Equal(new FloatValue(10), savedBeforeTheInterval);
        Assert.Equal(new FloatValue(12), SavedSetpoint());
        Assert.Equal(savesBefore + 1, SaveCount());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_interval_save_does_not_write_when_a_structural_change_already_saved_everything()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesEveryInterval.Create(TimeSpan.FromMinutes(1)));
        await space.WriteNow(Setpoint, 11);
        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);
        var savesAfterTheStructuralChange = SaveCount();

        _clock.Advance(TimeSpan.FromMinutes(1));
        await Silo.FireAllTimersAsync();

        Assert.Equal(savesAfterTheStructuralChange, SaveCount());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task With_only_on_deactivation_writes_are_saved_on_deactivation_only()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesOnlyOnDeactivation.Instance);

        await space.WriteNow(Setpoint, 11);
        await Silo.FireAllTimersAsync();
        var savedWhileActive = SavedSetpoint();
        await space.OnDeactivateAsync(new DeactivationReason(DeactivationReasonCode.ShuttingDown, ""), CancellationToken.None);

        Assert.Equal(new FloatValue(10), savedWhileActive);
        Assert.Equal(new FloatValue(11), SavedSetpoint());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_a_variable_is_saved_immediately_whatever_the_policy()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesOnlyOnDeactivation.Instance);

        await space.AddVariables([NewFloat(Temperature, 20)], VariableConflictPolicy.Fail);

        Assert.True(Silo.SavedSpace().VariablesByPath.ContainsKey(Temperature));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_variable_is_saved_immediately_whatever_the_policy()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesOnlyOnDeactivation.Instance);

        await space.RemoveVariables([Setpoint]);

        Assert.False(Silo.SavedSpace().VariablesByPath.ContainsKey(Setpoint));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_empty_policy_is_rejected_and_writes_keep_working()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesOnEveryChange.Instance);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await space.SetValuesPersistence(default));
        await space.WriteNow(Setpoint, 11);

        Assert.Equal(new FloatValue(11), SavedSetpoint());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task After_reactivation_writes_not_yet_saved_are_lost()
    {
        var space = await CreateSpaceWithTheSetpoint(PersistValuesEveryInterval.Create(TimeSpan.FromMinutes(1)));
        await space.WriteNow(Setpoint, 11);

        var reactivated = await ReactivateInANewSilo(SpaceId, Silo.SavedSpace());

        Assert.Equal(new FloatValue(10), await reactivated.ValueOf(Setpoint));
    }

    async Task<SpaceGrain> CreateSpaceWithTheSetpoint(ValuesPersistencePolicy policy)
    {
        var space = await Silo.CreateGrainAsync<SpaceGrain>(SpaceId);
        await space.SetValuesPersistence(policy);
        await space.AddVariables([NewFloat(Setpoint, 10)], VariableConflictPolicy.Fail);
        return space;
    }

    VariableValue SavedSetpoint() => Silo.SavedSpace().VariablesByPath[Setpoint].Value;

    int SaveCount() => Silo.StorageManager.GetStorageStats(SpaceGrain.StateName)?.Writes ?? 0;
}
