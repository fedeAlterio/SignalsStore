using R3;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Protocol;
using SignalStore.Engine.Spaces.Protocol.Outbox;

namespace SignalStore.Engine.Spaces.Existence;

public sealed class ExistenceWatchedByOtherPartitions(SpaceSignalModel space, IPersistentState<SpaceGrainState> savedSpace, CrossPartitionOutbox outbox, CrossGrainOrderSource orders, Action sendTheMessagesSoon) : IDisposable
{
    readonly ObservationsOfThePathsOtherPartitionsUse _observations = new();

    public void StartObservingEverySavedWatchedPath()
    {
        foreach (var path in savedSpace.State.ExistenceWatchersByPath.Keys)
        {
            StartObserving(path);
        }
    }

    public void DeliverTheCurrentExistenceTo(SpacePartitionIdentity watcher, VariablePath path)
    {
        if (!_observations.IsObserving(path))
        {
            StartObserving(path);
            return;
        }

        outbox.DeliverTheExistence(watcher, new DeliveredExistenceChange(path, new ObservedExistence(space.HoldsAVariableOrANamespaceAt(path)), orders.Next()));
    }

    public void TellTheWatcherThatThePathIsNoLongerHeldHere(SpacePartitionIdentity watcher, VariablePath path) =>
        outbox.DeliverTheExistence(watcher, new DeliveredExistenceChange(path, ExistenceNoLongerHeldHere.Instance, orders.Next()));

    public bool HandOverThePathsNoLongerHeldHere(Func<VariablePath, bool> holdsThePath)
    {
        var handedOver = savedSpace.State.ExistenceWatchersByPath.Where(entry => !holdsThePath(entry.Key)).ToList();
        foreach (var (path, watchers) in handedOver)
        {
            foreach (var watcher in watchers)
            {
                TellTheWatcherThatThePathIsNoLongerHeldHere(watcher, path);
            }
        }

        savedSpace.State = savedSpace.State with { ExistenceWatchersByPath = savedSpace.State.ExistenceWatchersByPath.RemoveRange(handedOver.Select(static entry => entry.Key)) };
        StopObservingWhatNoPartitionWatches();
        sendTheMessagesSoon();
        return handedOver.Count > 0;
    }

    public void StopObservingWhatNoPartitionWatches() => _observations.StopObservingThePathsNoPartitionUses(savedSpace.State.ExistenceWatchersByPath.ContainsKey);

    public void Dispose() => _observations.Dispose();

    void StartObserving(VariablePath path) =>
        _observations.KeepTheObservationOf(path, Signal.ComputedObservable(() => space.ExistenceOfTheCheckedPath(path)).Subscribe(exists => DeliverToEveryWatcher(path, exists)));

    void DeliverToEveryWatcher(VariablePath path, bool exists)
    {
        var delivered = new DeliveredExistenceChange(path, new ObservedExistence(exists), orders.Next());
        foreach (var watcher in savedSpace.State.ExistenceWatchersByPath.GetValueOrDefault(path, []))
        {
            outbox.DeliverTheExistence(watcher, delivered);
        }

        sendTheMessagesSoon();
    }
}
