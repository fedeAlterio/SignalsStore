using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;

public static class ChildPartitionRoutingHelpers
{
    public static VariablePath? PartitionRootHolding(this ChildPartitionRouting routing, VariablePath path)
    {
        if (routing.HasNoChildPartition)
        {
            return null;
        }

        VariablePath? shallowestPartitionRoot = null;
        foreach (var ancestor in path.Ancestors)
        {
            if (routing.RunsOnItsOwnGrain(ancestor))
            {
                shallowestPartitionRoot = ancestor;
            }
        }

        return shallowestPartitionRoot;
    }

    public static VariablePath? PartitionRootHoldingTheChildrenOf(this ChildPartitionRouting routing, VariablePath namespacePath) =>
        routing.PartitionRootHolding(namespacePath) ?? (routing.RunsOnItsOwnGrain(namespacePath) ? namespacePath : null);

    public static bool RunsOnItsOwnGrain(this ChildPartitionRouting routing, VariablePath namespacePath) =>
        routing.NamespacesOnTheirOwnGrain.Contains(namespacePath) || routing.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath);

    public static bool RunsOnItsOwnGrainBecauseItsParentAsksForIt(this ChildPartitionRouting routing, VariablePath namespacePath) =>
        namespacePath.HasParent && routing.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Contains(namespacePath.Parent);
}
