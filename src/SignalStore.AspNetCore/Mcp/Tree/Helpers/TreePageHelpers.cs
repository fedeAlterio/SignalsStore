using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.VariableIndex.Search;

namespace SignalStore.AspNetCore.Mcp.Tree.Helpers;

public static class TreePageHelpers
{
    public static bool IsTheGrainOf(this SpacePartitionIdentity partition, VariablePath? namespacePath) =>
        partition.Value is TheNamespacePartition ownGrain && ownGrain.Path == namespacePath;

    public static IReadOnlyList<object?> PageWithTheNamespacesFirst(this IReadOnlyList<SpaceTreeChild> children, PageRange range) =>
        [.. children.Select(static child => child.Value).OrderBy(static child => child is NamespaceInTheTree ? 0 : 1).Skip(range.Skip).Take(range.Take)];
}
