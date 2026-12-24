using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.ValuesPersistence;

public sealed class SavedSpaceOfAPartition(IPersistentState<SpaceGrainState> storedSpace) : IPersistentState<SpaceGrainState>
{
    SpaceGrainState? _stateSetSinceTheLastRead;

    public SpaceGrainState State
    {
        get => _stateSetSinceTheLastRead ?? storedSpace.State;
        set => _stateSetSinceTheLastRead = value;
    }

    public string? Etag => storedSpace.Etag;

    public bool RecordExists => storedSpace.RecordExists;

    public Task WriteStateAsync()
    {
        CopyTheStateIntoTheStoredSpaceWithoutWritingIt();
        return storedSpace.WriteStateAsync();
    }

    public async Task ReadStateAsync()
    {
        await storedSpace.ReadStateAsync();
        _stateSetSinceTheLastRead = null;
    }

    public async Task ClearStateAsync()
    {
        await storedSpace.ClearStateAsync();
        _stateSetSinceTheLastRead = null;
    }

    public Task ReadOnlyTheVersionInTheStorage()
    {
        _stateSetSinceTheLastRead = State;
        return storedSpace.ReadStateAsync();
    }

    public void CopyTheStateIntoTheStoredSpaceWithoutWritingIt() => storedSpace.State = State;
}
