using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.Routing;

namespace SignalStore.Engine.Spaces.Partitions;

public sealed record SpacePartitionTopology(ISpacePartitionRegistry Registry, SpacePartitionDirectory Directory);
