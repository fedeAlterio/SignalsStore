using System.Runtime.CompilerServices;
using R3;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Streaming;

public sealed class SpaceValueStream(SpaceSignalModel space, IReadOnlyList<VariablePath> paths, Observable<IReadOnlyList<VariablePath>> namespacesMovedToTheirOwnGrain)
{
    readonly VariablePath[] _distinctPaths = [.. paths.Distinct()];
    readonly CoalescingChangeQueue<VariablePath, StreamedVariableChange> _pendingChanges = new();

    public async IAsyncEnumerable<ValueStreamFrame> StreamFrames([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        RejectMoreThanTheMaximumStreamedPaths();
        using var subscriptions = SubscribeToTheLaterChangesOfEachPath();
        using var endWhenAPathMoves = namespacesMovedToTheirOwnGrain.Subscribe(EndIfAPathMovedWith);
        yield return new FullValueStreamFrame(space.SnapshotsOf(_distinctPaths));
        await foreach (var changes in _pendingChanges.ReadPendingChangesAsync(cancellationToken))
        {
            yield return changes.ToChangedValuesFrame();
        }
    }

    void RejectMoreThanTheMaximumStreamedPaths()
    {
        if (_distinctPaths.Length > ValueStreamLimits.MaximumStreamedPaths)
        {
            throw new SignalStoreValidationException($"A stream can follow at most {ValueStreamLimits.MaximumStreamedPaths} variables, received {_distinctPaths.Length}.");
        }
    }

    void EndIfAPathMovedWith(IReadOnlyList<VariablePath> movedNamespaces)
    {
        var movedPaths = _distinctPaths.Where(path => movedNamespaces.Any(moved => path.IsStrictlyBelow(moved))).ToList();
        if (movedPaths.Count > 0)
        {
            _pendingChanges.EndWith(new PathOwnedByAnotherPartitionException($"'{movedPaths[0]}'"));
        }
    }

    IDisposable SubscribeToTheLaterChangesOfEachPath() =>
        Disposable.Combine([.. _distinctPaths.Select(SubscribeToTheLaterChangesOf)]);

    IDisposable SubscribeToTheLaterChangesOf(VariablePath path) =>
        Signal.ComputedObservable(() => SnapshotTrackingEverythingAReaderSees(path))
            .Skip(1)
            .Subscribe(snapshot => _pendingChanges.Publish(path, snapshot.ToStreamedVariableChange(path)));

    VariableSnapshot? SnapshotTrackingEverythingAReaderSees(VariablePath path)
    {
        var variable = space.FindVariable(path);
        variable?.TrackTheMetadata();
        return variable?.ToSnapshot();
    }
}
