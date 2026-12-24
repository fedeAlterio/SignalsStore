namespace SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

public static class GrainFactoryPartitionHelpers
{
    public static ISpacePartition GetPartition(this IGrainFactory grains, SpacePartitionIdentity partition) => partition.Value switch
    {
        TheRootPartition root => grains.GetGrain<ISpaceGrain>(root.SpaceId),
        TheNamespacePartition namespacePartition => grains.GetGrain<ISpaceNamespaceGrain>(namespacePartition.GrainKey),
        _ => throw new ArgumentOutOfRangeException(nameof(partition))
    };

    public static ISpaceNamespaceGrain GetNamespacePartition(this IGrainFactory grains, TheNamespacePartition partition) =>
        grains.GetGrain<ISpaceNamespaceGrain>(partition.GrainKey);
}
