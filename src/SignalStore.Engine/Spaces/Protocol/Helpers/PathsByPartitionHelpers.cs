using System.Collections.Immutable;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Protocol.Helpers;

public static class PathsByPartitionHelpers
{
    extension(ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>> pathsByPartition)
    {
        public ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>> WithThePathsAt(SpacePartitionIdentity partition, IEnumerable<VariablePath> paths) =>
            pathsByPartition.SetItem(partition, pathsByPartition.GetValueOrDefault(partition, []).Union(paths));

        public ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>> WithoutThePathsAt(SpacePartitionIdentity partition, IEnumerable<VariablePath> paths)
        {
            if (!pathsByPartition.TryGetValue(partition, out var current))
            {
                return pathsByPartition;
            }

            var remaining = current.Except(paths);
            return remaining.IsEmpty ? pathsByPartition.Remove(partition) : pathsByPartition.SetItem(partition, remaining);
        }
    }

    extension(SpaceGrainState saved)
    {
        public SpaceGrainState WithoutTheDeliveredStops(SpacePartitionIdentity owner, MessagesBetweenPartitions delivered) =>
            saved with
            {
                PathsToStopFollowingByOwner = saved.PathsToStopFollowingByOwner.WithoutThePathsAt(owner, delivered.PathsToStopFollowing),
                PathsToStopWatchingTheExistenceOfByOwner = saved.PathsToStopWatchingTheExistenceOfByOwner.WithoutThePathsAt(owner, delivered.PathsToStopWatchingTheExistenceOf)
            };
    }
}
