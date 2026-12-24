using System.Collections.Immutable;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Replicas.Helpers;

public static class RemoteWritesHelpers
{
    extension(SpaceGrainState saved)
    {
        public bool HasAPendingRemoteWriteOf(SpacePartitionIdentity owner, VariablePath path) =>
            saved.PendingRemoteWritesByOwner.TryGetValue(owner, out var writesByPath) && writesByPath.ContainsKey(path);

        public SpaceGrainState WithThePendingRemoteWrite(SpacePartitionIdentity owner, RemoteWrite write) =>
            saved with { PendingRemoteWritesByOwner = saved.PendingRemoteWritesByOwner.SetItem(owner, saved.PendingRemoteWritesByOwner.GetValueOrDefault(owner, ImmutableDictionary<VariablePath, RemoteWrite>.Empty).SetItem(write.Path, write)) };

        public SpaceGrainState WithoutTheDeliveredRemoteWrites(SpacePartitionIdentity owner, IReadOnlyList<RemoteWrite> delivered)
        {
            if (!saved.PendingRemoteWritesByOwner.TryGetValue(owner, out var writesByPath))
            {
                return saved;
            }

            foreach (var write in delivered)
            {
                if (writesByPath.TryGetValue(write.Path, out var pending) && !pending.Order.IsNewerThan(write.Order))
                {
                    writesByPath = writesByPath.Remove(write.Path);
                }
            }

            return saved with { PendingRemoteWritesByOwner = writesByPath.IsEmpty ? saved.PendingRemoteWritesByOwner.Remove(owner) : saved.PendingRemoteWritesByOwner.SetItem(owner, writesByPath) };
        }

        public bool IsNewerThanTheLastAppliedRemoteWrite(SpacePartitionIdentity writer, RemoteWrite write) =>
            !saved.LastAppliedRemoteWriteOrdersByWriter.TryGetValue(writer, out var ordersByPath)
            || !ordersByPath.TryGetValue(write.Path, out var lastApplied)
            || write.Order.IsNewerThan(lastApplied);

        public SpaceGrainState WithTheAppliedRemoteWrite(SpacePartitionIdentity writer, RemoteWrite write) =>
            saved with
            {
                LastAppliedRemoteWriteOrdersByWriter = saved.LastAppliedRemoteWriteOrdersByWriter.SetItem(
                    writer,
                    saved.LastAppliedRemoteWriteOrdersByWriter.GetValueOrDefault(writer, ImmutableDictionary<VariablePath, CrossGrainOrder>.Empty).SetItem(write.Path, write.Order))
            };
    }
}
