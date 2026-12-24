using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.VariableIndex.Dtos;
using SignalStore.Engine.Spaces.VariableIndex.Helpers;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.VariableIndex;

public sealed class VariableIndexOfAPartition(
    Lazy<SpacePartitionIdentity> partition,
    SpaceSignalModel space,
    SavedSpaceOfAPartition savedSpace,
    SavedSpaceWriter savedSpaceWriter,
    IVariableIndexStore store,
    SpaceWakeUpReasonSwitch wakeUp,
    ILogger logger)
{
    readonly PathsWithStaleCopies _pathsWithStaleRows = new();
    readonly OperationsOneAfterAnother _writes = new();

    public void NoteThatTheTreeChangedAt(IReadOnlyCollection<VariablePath> paths)
    {
        foreach (var path in paths)
        {
            _pathsWithStaleRows.MarkStale(path);
        }

        RememberTheTreePathsStillToIndex(savedSpace.State.TreePathsStillToIndex.Including(paths));
    }

    public void NoteThatANamespaceChanged(VariablePath path)
    {
        if (partition.Value.DefinesTheNamespace(path))
        {
            NoteThatTheTreeChangedAt([path]);
        }
    }

    public ValueTask WriteTheSavedChangesOrTryAgainAtTheNextWakeUp() => new(_writes.Run(() => TryAgainAtTheNextWakeUpIfItFails(WriteTheSavedChanges)));

    public ValueTask WriteTheChangesLeftByAnEarlierFailure() => new(_writes.Run(() => TryAgainAtTheNextWakeUpIfItFails(SaveThenWriteTheChangesLeft)));

    async Task TryAgainAtTheNextWakeUpIfItFails(Func<ValueTask> writeTheChanges)
    {
        try
        {
            await writeTheChanges();
            wakeUp.KeepTheSpaceAwakeWhile(false);
        }
        catch (Exception failure)
        {
            wakeUp.KeepTheSpaceAwakeWhile(true);
            logger.LogWarning(failure, "The variable index of space {SpaceId} is behind: searches do not see the last changes until the next attempt.", partition.Value.SpaceId);
        }
    }

    async ValueTask SaveThenWriteTheChangesLeft()
    {
        if (savedSpace.RecordExists && savedSpace.State.TreePathsStillToIndex.Value is not NoTreePathToIndex)
        {
            await savedSpaceWriter.SaveTheSpaceNow();
            await WriteTheSavedChanges();
        }
    }

    async ValueTask WriteTheSavedChanges()
    {
        if (savedSpace.State.TreePathsStillToIndex.Value is not TreePathsToIndex paths)
        {
            return;
        }

        var writtenRows = _pathsWithStaleRows.TakeASnapshot();
        await store.Write(partition.Value, space.ChangeThatIndexes(paths, partition.Value), CancellationToken.None);
        _pathsWithStaleRows.MarkUpToDate(writtenRows);
        RememberTheTreePathsStillToIndex(new TreePathsStillToIndex(NoTreePathToIndex.Instance).Including(_pathsWithStaleRows.TakeASnapshot().Paths));
        if (paths.Value is EveryTreePathToIndex)
        {
            await SaveThatTheWholeIndexIsWritten();
        }
    }

    ValueTask SaveThatTheWholeIndexIsWritten() => savedSpaceWriter.SaveTheSpaceNow();

    void RememberTheTreePathsStillToIndex(TreePathsStillToIndex paths) =>
        savedSpace.State = savedSpace.State with { TreePathsStillToIndex = paths };
}
