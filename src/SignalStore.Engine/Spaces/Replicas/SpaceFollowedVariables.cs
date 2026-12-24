using R3;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Contracts.Spaces.Protocol.Helpers;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;
using SignalStore.Engine.Spaces.Protocol;
using SignalStore.Engine.Spaces.Protocol.Outbox;
using SignalStore.Engine.Spaces.Replicas.Helpers;

namespace SignalStore.Engine.Spaces.Replicas;

public sealed class SpaceFollowedVariables(SpaceSignalModel space, IPersistentState<SpaceGrainState> savedSpace, CrossPartitionOutbox outbox, CrossGrainOrderSource orders, Action sendTheMessagesSoon) : IDisposable
{
    readonly ObservationsOfThePathsOtherPartitionsUse _observations = new();
    readonly Dictionary<VariablePath, HashSet<SpacePartitionIdentity>> _consumersExpectedByPath = [];

    public bool IsFollowedByAnotherPartition(VariablePath path) =>
        savedSpace.State.ConsumersByFollowedPath.ContainsKey(path) || _consumersExpectedByPath.ContainsKey(path);

    public void ExpectTheFollowOf(SpacePartitionIdentity consumer, IEnumerable<VariablePath> paths)
    {
        foreach (var path in paths)
        {
            _consumersExpectedByPath.TryAdd(path, []);
            _consumersExpectedByPath[path].Add(consumer);
        }
    }

    public void StopExpectingTheFollowOf(SpacePartitionIdentity consumer, IEnumerable<VariablePath> paths)
    {
        foreach (var path in paths)
        {
            if (_consumersExpectedByPath.TryGetValue(path, out var consumers) && consumers.Remove(consumer) && consumers.Count == 0)
            {
                _consumersExpectedByPath.Remove(path);
            }
        }
    }

    public void StartObservingEverySavedFollowedPath()
    {
        foreach (var path in savedSpace.State.ConsumersByFollowedPath.Keys)
        {
            StartObserving(path);
        }
    }

    public void DeliverTheCurrentStateTo(SpacePartitionIdentity consumer, VariablePath path)
    {
        if (!_observations.IsObserving(path))
        {
            StartObserving(path);
            return;
        }

        outbox.Deliver(consumer, new DeliveredReplicaChange(path, space.ReplicatedVariableAt(path).ToReplicaChange(), orders.Next()));
    }

    public void TellTheConsumerThatThePathIsNoLongerHeldHere(SpacePartitionIdentity consumer, VariablePath path) =>
        outbox.Deliver(consumer, new DeliveredReplicaChange(path, MissingReplicatedVariable.Instance, orders.Next()));

    public void StopObservingWhatNoPartitionFollows() => _observations.StopObservingThePathsNoPartitionUses(IsFollowedByAnotherPartition);

    public void Dispose() => _observations.Dispose();

    void StartObserving(VariablePath path) =>
        _observations.KeepTheObservationOf(path, new ObservationOfAFollowedVariable(Signal.ComputedObservable(() => Observe(path)), change => DeliverToEveryConsumer(path, change)));

    ObservedFollowedVariable Observe(VariablePath path) =>
        space.FindVariable(path) is { } variable ? new ObservedExistingVariable(variable, variable.Value) : MissingReplicatedVariable.Instance;

    void DeliverToEveryConsumer(VariablePath path, ReplicaChange change)
    {
        var delivered = new DeliveredReplicaChange(path, change, orders.Next());
        foreach (var consumer in savedSpace.State.ConsumersByFollowedPath.GetValueOrDefault(path, []))
        {
            outbox.Deliver(consumer, delivered);
        }

        sendTheMessagesSoon();
    }

    sealed class ObservationOfAFollowedVariable : IDisposable
    {
        readonly IDisposable _subscription;
        ObservedFollowedVariable _lastObserved = MissingReplicatedVariable.Instance;

        public ObservationOfAFollowedVariable(Observable<ObservedFollowedVariable> observations, Action<ReplicaChange> deliver) =>
            _subscription = observations.Subscribe(observed => deliver(ChangeSinceTheLastObservation(observed)));

        public void Dispose() => _subscription.Dispose();

        ReplicaChange ChangeSinceTheLastObservation(ObservedFollowedVariable observed)
        {
            var lastObserved = _lastObserved;
            _lastObserved = observed;
            return (lastObserved.Value, observed.Value) switch
            {
                (_, MissingReplicatedVariable missing) => missing,
                (ObservedExistingVariable last, ObservedExistingVariable existing) when ReferenceEquals(last.Variable, existing.Variable) =>
                    new ReplicatedValueChange(existing.Value, existing.Variable.ValueChangedAtWithoutTrackingIt()),
                (_, ObservedExistingVariable existing) =>
                    new ExistingReplicatedVariable(existing.Variable.Kind.Definition, existing.Value, existing.Variable.ValueChangedAtWithoutTrackingIt()),
                _ => throw new InvalidOperationException("An observed followed variable must hold one of its cases.")
            };
        }
    }
}
