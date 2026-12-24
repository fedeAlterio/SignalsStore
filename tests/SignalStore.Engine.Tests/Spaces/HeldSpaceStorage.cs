using Orleans.Core;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Tests.Spaces;

public sealed class HeldSpaceStorage : IStorage<SpaceGrainState>
{
    TaskCompletionSource? _heldWrites;
    bool _failsTheWrites;

    public SpaceGrainState State { get; set; } = new();

    public SpaceGrainState SavedState { get; private set; } = new();

    public string? Etag { get; private set; }

    public bool RecordExists { get; private set; }

    public void HoldTheWrites() => _heldWrites = new TaskCompletionSource();

    public void FailTheWritesWhile(bool isUnreachable) => _failsTheWrites = isUnreachable;

    public void ReleaseTheWrites()
    {
        var heldWrites = _heldWrites;
        _heldWrites = null;
        heldWrites?.SetResult();
    }

    public Task ClearStateAsync() => Task.CompletedTask;

    public async Task WriteStateAsync()
    {
        var stateToSave = State;
        if (_failsTheWrites)
        {
            throw new InvalidOperationException("The grain storage is unreachable.");
        }

        if (_heldWrites is { } heldWrites)
        {
            await heldWrites.Task;
        }

        SavedState = stateToSave;
        RecordExists = true;
    }

    public Task ReadStateAsync()
    {
        State = SavedState;
        return Task.CompletedTask;
    }
}
