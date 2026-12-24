using R3;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;
using SignalStore.Engine.Spaces.Protocol.Helpers;
using SignalStore.Engine.Spaces.Protocol.Outbox;
using SignalStore.Engine.Spaces.Replicas.Helpers;
using SignalStore.Engine.Spaces.ValuesPersistence;

namespace SignalStore.Engine.Spaces.Replicas;

public sealed class SpaceVariableReplicas(SpaceSignalModel space, IPersistentState<SpaceGrainState> savedSpace, SavedSpaceWriter savedSpaceWriter, CrossPartitionOutbox outbox)
{
    readonly Dictionary<VariablePath, int> _numberOfScriptsReadingByReplicaPath = [];
    readonly HashSet<VariablePath> _replicasThatMayHaveNoReader = [];

    public void RestoreTheSavedReplicas()
    {
        foreach (var (path, saved) in savedSpace.State.ReplicasByPath)
        {
            space.AddOrReplaceReplica(saved.ToReplicaSignalModel(path));
            _replicasThatMayHaveNoReader.Add(path);
        }
    }

    public void SendAgainTheSavedStops()
    {
        foreach (var (owner, paths) in savedSpace.State.PathsToStopFollowingByOwner)
        {
            foreach (var path in paths)
            {
                outbox.StopFollowing(owner, path);
            }
        }
    }

    public void AskTheOwnersToDeliverEveryReplicaAgain()
    {
        foreach (var replica in space.ReplicasByPath.Values)
        {
            outbox.Follow(replica.Owner, replica.Path);
        }
    }

    public IReadOnlyList<VariablePath> PathsWithoutAReplicaAmong(IEnumerable<VariablePath> pathsOfOtherPartitions) =>
        [.. pathsOfOtherPartitions.Where(path => space.FindReplica(path) is null).Distinct()];

    public IDisposable AddTheReplicasUntilDisposed(IReadOnlyList<VariablesDescribedByTheirOwner> describedByEachOwner)
    {
        var added = AddTheReplicasOf(describedByEachOwner);
        return Disposable.Create(() => RemoveEach(added));
    }

    public void StopFollowingTheReplicasOf(IReadOnlyList<VariablesDescribedByTheirOwner> describedByEachOwner)
    {
        foreach (var described in describedByEachOwner)
        {
            foreach (var variable in described.Variables)
            {
                outbox.StopFollowing(described.Owner, variable.Path);
            }
        }
    }

    public void FollowTheReplicasOf(IReadOnlyList<VariablesDescribedByTheirOwner> describedByEachOwner)
    {
        foreach (var described in describedByEachOwner)
        {
            foreach (var variable in described.Variables)
            {
                savedSpaceWriter.MarkStale(variable.Path);
                savedSpace.State = savedSpace.State with { PathsToStopFollowingByOwner = savedSpace.State.PathsToStopFollowingByOwner.WithoutThePathsAt(described.Owner, [variable.Path]) };
                outbox.Follow(described.Owner, variable.Path);
            }
        }
    }

    public void CountTheReplicasReadBy(SpaceVariableSignalModel variable)
    {
        foreach (var path in variable.Kind.PathsItUses)
        {
            if (space.FindReplica(path) is not null)
            {
                _numberOfScriptsReadingByReplicaPath[path] = _numberOfScriptsReadingByReplicaPath.GetValueOrDefault(path) + 1;
            }
        }
    }

    public void ForgetTheReplicasReadBy(SpaceVariableSignalModel variable)
    {
        foreach (var path in variable.Kind.PathsItUses)
        {
            if (_numberOfScriptsReadingByReplicaPath.TryGetValue(path, out var readers))
            {
                _numberOfScriptsReadingByReplicaPath[path] = readers - 1;
                _replicasThatMayHaveNoReader.Add(path);
            }
        }
    }

    public void StopReplicatingWhatNoScriptReads()
    {
        foreach (var path in _replicasThatMayHaveNoReader)
        {
            if (_numberOfScriptsReadingByReplicaPath.GetValueOrDefault(path) <= 0 && space.FindReplica(path) is { } replica)
            {
                _numberOfScriptsReadingByReplicaPath.Remove(path);
                space.RemoveReplica(path);
                savedSpaceWriter.MarkStale(path);
                savedSpace.State = savedSpace.State with { PathsToStopFollowingByOwner = savedSpace.State.PathsToStopFollowingByOwner.WithThePathsAt(replica.Owner, [path]) };
                outbox.StopFollowing(replica.Owner, path);
            }
        }

        _replicasThatMayHaveNoReader.Clear();
    }

    public void ApplyTheChangesDeliveredBy(SpacePartitionIdentity owner, IReadOnlyList<DeliveredReplicaChange> changes)
    {
        using (Signal.BatchScope())
        {
            foreach (var change in changes)
            {
                ApplyTheChangeDeliveredBy(owner, change);
            }
        }
    }

    void ApplyTheChangeDeliveredBy(SpacePartitionIdentity owner, DeliveredReplicaChange change)
    {
        if (space.FindReplica(change.Path) is not { } replica || !replica.Owner.Equals(owner))
        {
            outbox.StopFollowing(owner, change.Path);
            return;
        }

        if (replica.ApplyIfNewer(change))
        {
            savedSpaceWriter.MarkStale(change.Path);
        }
    }

    List<VariableReplicaSignalModel> AddTheReplicasOf(IReadOnlyList<VariablesDescribedByTheirOwner> describedByEachOwner)
    {
        var added = new List<VariableReplicaSignalModel>();
        foreach (var described in describedByEachOwner)
        {
            foreach (var variable in described.Variables)
            {
                var replica = new VariableReplicaSignalModel(variable.Path, described.Owner, variable.Variable, CrossGrainOrder.BeforeAnyMessage);
                space.AddOrReplaceReplica(replica);
                added.Add(replica);
            }
        }

        return added;
    }

    void RemoveEach(List<VariableReplicaSignalModel> replicas)
    {
        foreach (var replica in replicas)
        {
            space.RemoveReplica(replica.Path);
        }
    }
}
