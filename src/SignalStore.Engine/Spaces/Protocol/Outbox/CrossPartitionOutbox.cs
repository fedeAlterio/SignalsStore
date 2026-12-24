using System.Diagnostics.CodeAnalysis;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

namespace SignalStore.Engine.Spaces.Protocol.Outbox;

public sealed class CrossPartitionOutbox
{
    readonly Dictionary<SpacePartitionIdentity, MessagesWaitingForAPartition> _waitingByDestination = [];
    readonly HashSet<SpacePartitionIdentity> _destinationsWithABatchInFlight = [];

    public bool HasMessagesToSend => _destinationsWithABatchInFlight.Count > 0 || _waitingByDestination.Count > 0;

    public bool HasMessagesWaitingForADestinationWithNothingInFlight =>
        _waitingByDestination.Keys.Any(destination => !_destinationsWithABatchInFlight.Contains(destination));

    public void Follow(SpacePartitionIdentity owner, VariablePath path) => WaitingFor(owner).Follow(path);

    public void StopFollowing(SpacePartitionIdentity owner, VariablePath path) => WaitingFor(owner).StopFollowing(path);

    public void Deliver(SpacePartitionIdentity consumer, DeliveredReplicaChange change) => WaitingFor(consumer).Deliver(change);

    public void Write(SpacePartitionIdentity owner, RemoteWrite write) => WaitingFor(owner).Write(write);

    public void WatchTheExistenceOf(SpacePartitionIdentity owner, VariablePath path) => WaitingFor(owner).WatchTheExistenceOf(path);

    public void StopWatchingTheExistenceOf(SpacePartitionIdentity owner, VariablePath path) => WaitingFor(owner).StopWatchingTheExistenceOf(path);

    public void DeliverTheExistence(SpacePartitionIdentity watcher, DeliveredExistenceChange change) => WaitingFor(watcher).DeliverTheExistence(change);

    public IReadOnlyList<SpacePartitionIdentity> TakeTheDestinationsReadyToSend()
    {
        var ready = _waitingByDestination.Keys.Where(destination => !_destinationsWithABatchInFlight.Contains(destination)).ToList();
        _destinationsWithABatchInFlight.UnionWith(ready);
        return ready;
    }

    public bool TryTakeTheNextBatchFor(SpacePartitionIdentity destination, [NotNullWhen(true)] out MessagesBetweenPartitions? batch)
    {
        batch = _waitingByDestination.Remove(destination, out var waiting) ? waiting.TakeEverything() : null;
        return batch is not null;
    }

    public void FinishSendingTo(SpacePartitionIdentity destination) => _destinationsWithABatchInFlight.Remove(destination);

    public bool HasMessagesNewerThanTheBatchInFlightTo(SpacePartitionIdentity destination) => _waitingByDestination.ContainsKey(destination);

    public void PutBackTheUndeliveredBatch(SpacePartitionIdentity destination, MessagesBetweenPartitions undelivered)
    {
        WaitingFor(destination).PutBackUnderTheNewerMessages(undelivered);
        _destinationsWithABatchInFlight.Remove(destination);
    }

    MessagesWaitingForAPartition WaitingFor(SpacePartitionIdentity destination)
    {
        if (!_waitingByDestination.TryGetValue(destination, out var waiting))
        {
            waiting = new MessagesWaitingForAPartition();
            _waitingByDestination[destination] = waiting;
        }

        return waiting;
    }
}
