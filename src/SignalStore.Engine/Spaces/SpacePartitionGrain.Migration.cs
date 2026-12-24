using Microsoft.Extensions.Logging;
using Orleans.Storage;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Spaces.Migration;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain : IGrainMigrationParticipant
{
    public void OnDehydrate(IDehydrationContext migration)
    {
        var notSaved = _savedSpaceWriter.CopyTheStaleValuesIntoTheSavedSpace();
        _savedSpace.CopyTheStateIntoTheStoredSpaceWithoutWritingIt();
        migration.TryAddValue(GrainMigrationSettings.PathsNotSavedKey, notSaved.Paths.ToArray());
        if (_crossGrainOrders.TryGetTheLastOrder(out var lastOrder))
        {
            migration.TryAddValue(GrainMigrationSettings.LastOrderKey, lastOrder);
        }
    }

    public void OnRehydrate(IRehydrationContext migration)
    {
        if (migration.TryGetValue<VariablePath[]>(GrainMigrationSettings.PathsNotSavedKey, out var pathsNotSaved) && pathsNotSaved is { Length: > 0 })
        {
            _savedSpaceWriter.TakeOverTheValuesAnotherActivationCouldNotSave(pathsNotSaved);
        }

        if (migration.TryGetValue<CrossGrainOrder>(GrainMigrationSettings.LastOrderKey, out var lastOrder) && lastOrder is not null)
        {
            _crossGrainOrders.ContinueAfter(lastOrder);
        }
    }

    async ValueTask SaveWhatThePreviousActivationCouldNotSave()
    {
        if (!_savedSpaceWriter.HasValuesAnotherActivationCouldNotSave)
        {
            return;
        }

        try
        {
            await _saveSchedule.SaveTheStaleValuesOrTryAgainWhenThePolicySays();
        }
        catch (Exception failure)
        {
            _logger.LogWarning(failure, "The grain of space {SpaceId} did not save the values its previous activation could not save: it tries again at its next save.", SpaceId);
        }
    }

    async ValueTask SaveTheStaleValuesBeforeStopping(DeactivationReason reason)
    {
        var save = _savedSpaceWriter.SaveIfAnyValueIsStale().AsTask();
        try
        {
            await (reason.ReasonCode == DeactivationReasonCode.Migrating
                ? save.WaitAsync(GrainMigrationSettings.LongestWaitForTheLastSaveOfAMovingGrain, _timeProvider)
                : save);
        }
        catch (Exception failure) when (failure is not InconsistentStateException)
        {
            save.Ignore();
            _logger.LogError(failure, "A grain of space {SpaceId} could not save its values while it stopped: they survive only if it is moving to another silo.", SpaceId);
        }
    }
}
