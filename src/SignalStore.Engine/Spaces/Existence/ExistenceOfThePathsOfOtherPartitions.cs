using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Existence.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Protocol.Helpers;
using SignalStore.Engine.Spaces.Protocol.Outbox;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Existence;

public sealed class ExistenceOfThePathsOfOtherPartitions(SpaceSignalModel space, IPersistentState<SpaceGrainState> savedSpace, SavedSpaceWriter savedSpaceWriter, CrossPartitionOutbox outbox, Func<VariablePath, bool> ownsThePath, Action findTheOwnersSoon)
{
    readonly HashSet<VariablePath> _pathsWhoseOwnerIsToFind = [];
    readonly ChangeCounterSignal _changesOfTheOwnershipOfThePaths = new();

    public bool HasPathsWhoseOwnerIsToFind => _pathsWhoseOwnerIsToFind.Count > 0;

    public bool HasReplicas => space.ExistenceReplicasByPath.Count > 0;

    public ExistenceOfAPathOfAnotherPartition ExistenceOfThePath(VariablePath path)
    {
        _changesOfTheOwnershipOfThePaths.TrackTheChanges();
        if (ownsThePath(path))
        {
            return KnownExistence.Create(space.ExistenceOfTheCheckedPath(path));
        }

        if (space.ExistenceReplicasByPath.TryGetValue(path, out var replica))
        {
            return KnownExistence.Create(replica.Exists);
        }

        FindTheOwnerOf(path);
        return ExistenceNotKnownYet.Instance;
    }

    public void TellThatTheOwnershipOfThePathsChanged() => _changesOfTheOwnershipOfThePaths.TellThatItChanged();

    public IReadOnlyList<VariablePath> TakeThePathsWhoseOwnerIsToFind()
    {
        var paths = _pathsWhoseOwnerIsToFind.Where(path => !ownsThePath(path) && !HasAReplica(path)).ToList();
        _pathsWhoseOwnerIsToFind.Clear();
        return paths;
    }

    public void FindAgainTheOwnersNotFound(IReadOnlyList<VariablePath> paths) => _pathsWhoseOwnerIsToFind.UnionWith(paths);

    public void WatchTheExistenceDescribedBy(ExistenceDescribedByTheOwner described)
    {
        using (Signal.BatchScope())
        {
            foreach (var (path, exists) in described.Paths)
            {
                ReplaceTheReplica(path, new ReplicatedExistence(described.Owner, exists, CrossGrainOrder.BeforeAnyMessage));
                savedSpace.State = savedSpace.State with { PathsToStopWatchingTheExistenceOfByOwner = savedSpace.State.PathsToStopWatchingTheExistenceOfByOwner.WithoutThePathsAt(described.Owner, [path]) };
                outbox.WatchTheExistenceOf(described.Owner, path);
            }
        }
    }

    public void ApplyTheExistenceChangesDeliveredBy(SpacePartitionIdentity owner, IReadOnlyList<DeliveredExistenceChange> changes)
    {
        using (Signal.BatchScope())
        {
            foreach (var delivered in changes)
            {
                ApplyTheExistenceChange(owner, delivered);
            }
        }
    }

    public void RestoreTheSavedExistenceReplicas()
    {
        foreach (var (path, replica) in savedSpace.State.ExistenceReplicasByPath)
        {
            space.ExistenceReplicasByPath[path] = replica;
        }
    }

    public void SendAgainTheSavedStops()
    {
        foreach (var (owner, paths) in savedSpace.State.PathsToStopWatchingTheExistenceOfByOwner)
        {
            foreach (var path in paths)
            {
                outbox.StopWatchingTheExistenceOf(owner, path);
            }
        }
    }

    public void AskTheOwnersToDeliverEveryExistenceAgain()
    {
        foreach (var (path, replica) in space.ExistenceReplicasByPath)
        {
            outbox.WatchTheExistenceOf(replica.Owner, path);
        }
    }

    public void StopWatchingWhatNoEffectChecks(IReadOnlySet<VariablePath> pathsCheckedByTheEffects)
    {
        foreach (var (path, replica) in space.ExistenceReplicasByPath.Where(entry => !pathsCheckedByTheEffects.Contains(entry.Key) || ownsThePath(entry.Key)).ToList())
        {
            RemoveTheReplica(path);
            savedSpace.State = savedSpace.State with { PathsToStopWatchingTheExistenceOfByOwner = savedSpace.State.PathsToStopWatchingTheExistenceOfByOwner.WithThePathsAt(replica.Owner, [path]) };
            outbox.StopWatchingTheExistenceOf(replica.Owner, path);
        }
    }

    void ApplyTheExistenceChange(SpacePartitionIdentity owner, DeliveredExistenceChange delivered)
    {
        if (!space.ExistenceReplicasByPath.TryGetValue(delivered.Path, out var replica) || !replica.Owner.Equals(owner))
        {
            outbox.StopWatchingTheExistenceOf(owner, delivered.Path);
            return;
        }

        if (!delivered.Order.IsNewerThan(replica.LastAppliedOrder))
        {
            return;
        }

        switch (delivered.Change.Value)
        {
            case ObservedExistence observed:
                ReplaceTheReplica(delivered.Path, replica with { Exists = observed.Exists, LastAppliedOrder = delivered.Order });
                break;
            case ExistenceNoLongerHeldHere:
                RemoveTheReplica(delivered.Path);
                FindTheOwnerOf(delivered.Path);
                break;
        }
    }

    bool HasAReplica(VariablePath path) => space.ExistenceReplicasByPath.ContainsKey(path);

    void FindTheOwnerOf(VariablePath path)
    {
        _pathsWhoseOwnerIsToFind.Add(path);
        findTheOwnersSoon();
    }

    void ReplaceTheReplica(VariablePath path, ReplicatedExistence replica)
    {
        space.ExistenceReplicasByPath[path] = replica;
        savedSpaceWriter.MarkStale(path);
    }

    void RemoveTheReplica(VariablePath path)
    {
        space.ExistenceReplicasByPath.Remove(path);
        savedSpaceWriter.MarkStale(path);
    }
}
