using System.Collections.Immutable;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;

namespace SignalStore.Engine.Spaces.Protocol.Helpers;

public static class PartitionsByPathHelpers
{
    extension(ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>> partitionsByPath)
    {
        public ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>> WithThePartitionAt(SpacePartitionIdentity partition, IEnumerable<VariablePath> paths)
        {
            var builder = partitionsByPath.ToBuilder();
            foreach (var path in paths)
            {
                builder[path] = builder.GetValueOrDefault(path, []).Add(partition);
            }

            return builder.ToImmutable();
        }

        public ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>> WithoutThePartitionAt(SpacePartitionIdentity partition, IEnumerable<VariablePath> paths)
        {
            var builder = partitionsByPath.ToBuilder();
            foreach (var path in paths)
            {
                var remainingPartitions = builder.GetValueOrDefault(path, []).Remove(partition);
                if (remainingPartitions.IsEmpty)
                {
                    builder.Remove(path);
                }
                else
                {
                    builder[path] = remainingPartitions;
                }
            }

            return builder.ToImmutable();
        }
    }
}
