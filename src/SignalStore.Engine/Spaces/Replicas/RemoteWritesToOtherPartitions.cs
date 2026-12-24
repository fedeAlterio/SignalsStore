using SignalsDotnet;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Helpers;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Protocol;
using SignalStore.Engine.Spaces.Protocol.Outbox;
using SignalStore.Engine.Spaces.Replicas.Helpers;
using SignalStore.Engine.Spaces.ValuesPersistence;

namespace SignalStore.Engine.Spaces.Replicas;

public sealed class RemoteWritesToOtherPartitions(
    IPersistentState<SpaceGrainState> savedSpace,
    SavedSpaceWriter savedSpaceWriter,
    CrossPartitionOutbox outbox,
    CrossGrainOrderSource orders,
    Func<ValueWrite, DateTimeOffset, WriteOutcome> writeValue,
    TimeProvider timeProvider,
    Action<RemoteWrite, string> tellThatAWriteCannotBeApplied,
    Action sendTheMessagesSoon)
{
    public void WriteAtTheOwner(VariableReplicaSignalModel replica, VariableValue value)
    {
        var write = new RemoteWrite(replica.Path, value, orders.Next());
        savedSpace.State = savedSpace.State.WithThePendingRemoteWrite(replica.Owner, write);
        outbox.Write(replica.Owner, write);
        savedSpaceWriter.MarkStale(replica.Path);
        sendTheMessagesSoon();
    }

    public void ForgetTheDelivered(SpacePartitionIdentity owner, IReadOnlyList<RemoteWrite> delivered)
    {
        if (delivered.Count == 0)
        {
            return;
        }

        savedSpace.State = savedSpace.State.WithoutTheDeliveredRemoteWrites(owner, delivered);
        foreach (var write in delivered)
        {
            savedSpaceWriter.MarkStale(write.Path);
        }
    }

    public void ApplyTheWritesOf(SpacePartitionIdentity writer, IReadOnlyList<RemoteWrite> writes)
    {
        var now = timeProvider.GetUtcNow();
        using (Signal.BatchScope())
        {
            foreach (var write in writes.Where(write => savedSpace.State.IsNewerThanTheLastAppliedRemoteWrite(writer, write)))
            {
                savedSpace.State = savedSpace.State.WithTheAppliedRemoteWrite(writer, write);
                if (writeValue(new ValueWrite(write.Path, write.Value, MeasuredNow.Instance), now).RejectionReasonAt(write.Path) is { } reason)
                {
                    tellThatAWriteCannotBeApplied(write, reason);
                }
            }
        }
    }

    public void RestoreTheWritesStillToDeliver()
    {
        foreach (var (owner, writesByPath) in savedSpace.State.PendingRemoteWritesByOwner)
        {
            foreach (var write in writesByPath.Values)
            {
                outbox.Write(owner, write);
            }
        }
    }
}
