using Orleans.TestKit;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Storage;
using SignalStore.Engine.Tests.VariableIndex;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class WakeUpAfterAnIndexedSpaceCouldNotBeSavedTests
{
    readonly TestKitSilo _silo = new();
    readonly HeldSpaceStorage _storage = new();
    readonly InMemoryVariableIndex _index = new();

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_wake_up_stops_once_nothing_is_left_to_index()
    {
        var space = await SpaceWhoseStorageFailsRightAfterTheIndexIsWritten();
        await space.AddVariables([NewFloat(VariablePath.ParseOrThrow("room1.speed"), 1)], VariableConflictPolicy.Fail);
        var reminderAfterTheFailedSave = await WakeUpReminderOf(space);
        _storage.FailTheWritesWhile(false);

        await space.TickTheWakeUpReminder();

        Assert.NotNull(reminderAfterTheFailedSave);
        Assert.Null(await WakeUpReminderOf(space));
    }

    async Task<SpaceGrain> SpaceWhoseStorageFailsRightAfterTheIndexIsWritten()
    {
        _silo.AddAFakeClock();
        _silo.AddPersistentStateStorage(SpaceGrain.StateName, SignalStoreGrainStorage.Name, _storage);
        _silo.AddTheSharedScriptCompiler();
        _silo.AddService<IVariableIndexStore>(_index);
        _index.TellEveryChangeTo(_ =>
        {
            _storage.FailTheWritesWhile(true);
            return ValueTask.CompletedTask;
        });
        return await _silo.CreateGrainAsync<SpaceGrain>(Guid.NewGuid());
    }

    Task<IGrainReminder?> WakeUpReminderOf(SpaceGrain space) => _silo.ReminderRegistry.GetReminder(space.GetGrainId(), SpaceWakeUpReminder.Name);
}
