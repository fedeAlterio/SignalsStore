using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.Dtos;

namespace SignalStore.Engine.Spaces.Protocol.Helpers;

public static class PartitionsUsingThePathsHelpers
{
    extension(SpaceGrainState saved)
    {
        public bool TalksToOtherPartitions =>
            !saved.ConsumersByFollowedPath.IsEmpty || !saved.ReplicasByPath.IsEmpty || !saved.PendingRemoteWritesByOwner.IsEmpty || !saved.ExistenceWatchersByPath.IsEmpty;

        public SpaceGrainState WithTheConsumerFollowing(SpacePartitionIdentity consumer, IReadOnlyList<VariablePath> paths) =>
            saved with { ConsumersByFollowedPath = saved.ConsumersByFollowedPath.WithThePartitionAt(consumer, paths) };

        public SpaceGrainState WithTheConsumerNoLongerFollowing(SpacePartitionIdentity consumer, IReadOnlyList<VariablePath> paths) =>
            saved with { ConsumersByFollowedPath = saved.ConsumersByFollowedPath.WithoutThePartitionAt(consumer, paths) };

        public SpaceGrainState WithTheWatcherOfTheExistence(SpacePartitionIdentity watcher, IEnumerable<VariablePath> paths) =>
            saved with { ExistenceWatchersByPath = saved.ExistenceWatchersByPath.WithThePartitionAt(watcher, paths) };

        public SpaceGrainState WithoutTheWatcherOfTheExistence(SpacePartitionIdentity watcher, IEnumerable<VariablePath> paths) =>
            saved with { ExistenceWatchersByPath = saved.ExistenceWatchersByPath.WithoutThePartitionAt(watcher, paths) };
    }
}
