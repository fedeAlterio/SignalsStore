using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

public static class SpacePartitionOwnershipHelpers
{
    public static bool OwnsPath(this SpacePartitionIdentity partition, ChildPartitionRouting routing, VariablePath path) =>
        partition.HoldsThePathsBelowItsNamespace(path) && routing.PartitionRootHolding(path) is null;

    public static bool OwnsTheChildrenOf(this SpacePartitionIdentity partition, ChildPartitionRouting routing, TreeParent parent) => parent.Value switch
    {
        TheSpaceRoot => partition.Value is TheRootPartition,
        TheNamespaceAt namespaceAt => partition.HoldsTheChildrenOf(namespaceAt.Path) && routing.PartitionRootHoldingTheChildrenOf(namespaceAt.Path) is null,
        _ => throw new ArgumentOutOfRangeException(nameof(parent))
    };

    static bool HoldsThePathsBelowItsNamespace(this SpacePartitionIdentity partition, VariablePath path) => partition.Value switch
    {
        TheRootPartition => true,
        TheNamespacePartition namespacePartition => path.IsStrictlyBelow(namespacePartition.Path),
        _ => throw new InvalidOperationException("The partition identity is empty.")
    };

    static bool HoldsTheChildrenOf(this SpacePartitionIdentity partition, VariablePath namespacePath) => partition.Value switch
    {
        TheRootPartition => true,
        TheNamespacePartition namespacePartition => namespacePath.IsAtOrBelow(namespacePartition.Path),
        _ => throw new InvalidOperationException("The partition identity is empty.")
    };
}
