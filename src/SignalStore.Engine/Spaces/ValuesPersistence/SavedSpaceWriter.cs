using Orleans.Storage;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ValuesPersistence.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.ValuesPersistence;

public sealed class SavedSpaceWriter(SavedSpaceOfAPartition savedSpace, SpaceSignalModel space)
{
    readonly PathsWithStaleCopies _pathsWithStaleCopies = new();
    readonly OperationsOneAfterAnother _saves = new();
    bool _anotherActivationMayHaveSavedLast;

    public bool HasValuesAnotherActivationCouldNotSave => _anotherActivationMayHaveSavedLast;

    public bool HasStaleValues => _pathsWithStaleCopies.HasAny;

    public void MarkStale(VariablePath path) => _pathsWithStaleCopies.MarkStale(path);

    public ValueTask SaveTheSpaceNow() => new(_saves.Run(SaveTheSpaceAfterTheSavesInFlight));

    public ValueTask SaveIfAnyValueIsStale() => HasStaleValues ? SaveTheSpaceNow() : ValueTask.CompletedTask;

    public async ValueTask ReplaceAPartOfTheSavedSpaceAndSaveIt<TPart>(Func<SpaceGrainState, TPart> readThePart, Func<SpaceGrainState, TPart, SpaceGrainState> writeThePart, TPart newPart)
    {
        var partBeforeTheChange = readThePart(savedSpace.State);
        savedSpace.State = writeThePart(savedSpace.State, newPart);
        try
        {
            await SaveTheSpaceNow();
        }
        catch
        {
            savedSpace.State = writeThePart(savedSpace.State, partBeforeTheChange);
            throw;
        }
    }

    public StaleCopies CopyTheStaleValuesIntoTheSavedSpace()
    {
        var staleCopies = _pathsWithStaleCopies.TakeASnapshot();
        savedSpace.State = savedSpace.State.WithTheCurrentCopyOf(staleCopies.Paths, space);
        return staleCopies;
    }

    public void TakeOverTheValuesAnotherActivationCouldNotSave(IReadOnlyList<VariablePath> paths)
    {
        _anotherActivationMayHaveSavedLast = true;
        foreach (var path in paths)
        {
            MarkStale(path);
        }
    }

    async Task SaveTheSpaceAfterTheSavesInFlight()
    {
        var staleCopies = CopyTheStaleValuesIntoTheSavedSpace();
        await WriteTheSavedSpace();
        _pathsWithStaleCopies.MarkUpToDate(staleCopies);
    }

    async Task WriteTheSavedSpace()
    {
        try
        {
            await savedSpace.WriteStateAsync();
        }
        catch (InconsistentStateException) when (_anotherActivationMayHaveSavedLast)
        {
            await savedSpace.ReadOnlyTheVersionInTheStorage();
            await savedSpace.WriteStateAsync();
        }

        _anotherActivationMayHaveSavedLast = false;
    }
}
