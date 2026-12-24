using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Contracts.Spaces.Protocol.Helpers;

namespace SignalStore.Engine.Spaces.Protocol.Outbox;

public sealed class MessagesWaitingForAPartition
{
    readonly OpposingPathRequests _follows = new();
    readonly LatestMessageByPath<DeliveredReplicaChange> _replicaChanges = new(static change => change.Path, static (older, newer) => older.FollowedBy(newer));
    readonly LatestMessageByPath<RemoteWrite> _writes = new(static write => write.Path, static (_, newer) => newer);
    readonly OpposingPathRequests _existenceWatches = new();
    readonly LatestMessageByPath<DeliveredExistenceChange> _existenceChanges = new(static change => change.Path, static (_, newer) => newer);

    public bool IsEmpty => _follows.IsEmpty && _replicaChanges.IsEmpty && _writes.IsEmpty && _existenceWatches.IsEmpty && _existenceChanges.IsEmpty;

    public void Follow(VariablePath path) => _follows.Start(path);

    public void StopFollowing(VariablePath path) => _follows.Stop(path);

    public void Deliver(DeliveredReplicaChange change) => _replicaChanges.Add(change);

    public void Write(RemoteWrite write) => _writes.Add(write);

    public void WatchTheExistenceOf(VariablePath path) => _existenceWatches.Start(path);

    public void StopWatchingTheExistenceOf(VariablePath path) => _existenceWatches.Stop(path);

    public void DeliverTheExistence(DeliveredExistenceChange change) => _existenceChanges.Add(change);

    public MessagesBetweenPartitions TakeEverything()
    {
        var (pathsToFollow, pathsToStopFollowing) = _follows.TakeBoth();
        var (pathsToWatch, pathsToStopWatching) = _existenceWatches.TakeBoth();
        return new MessagesBetweenPartitions(
            pathsToStopFollowing,
            pathsToFollow,
            _replicaChanges.TakeEverything(),
            _writes.TakeEverything(),
            pathsToStopWatching,
            pathsToWatch,
            _existenceChanges.TakeEverything());
    }

    public void PutBackUnderTheNewerMessages(MessagesBetweenPartitions undelivered)
    {
        _follows.PutBackUnderTheNewer(undelivered.PathsToFollow, undelivered.PathsToStopFollowing);
        _replicaChanges.PutBackUnderTheNewer(undelivered.ReplicaChanges);
        _writes.PutBackUnderTheNewer(undelivered.Writes);
        _existenceWatches.PutBackUnderTheNewer(undelivered.PathsToWatchTheExistenceOf, undelivered.PathsToStopWatchingTheExistenceOf);
        _existenceChanges.PutBackUnderTheNewer(undelivered.ExistenceChanges);
    }
}
