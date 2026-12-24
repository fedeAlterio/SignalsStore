using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions.Dtos;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class SpacePartitionMoveHelpers
{
    public static bool HoldsSomethingStrictlyBelow(this SpaceSignalModel space, VariablePath namespacePath) =>
        space.VariablesByPath.Keys.Any(path => path.IsStrictlyBelow(namespacePath))
        || space.NamespacesByPath.Keys.Any(path => path.IsStrictlyBelow(namespacePath));

    public static void RejectANamespaceThatHoldsSomething(this SpaceSignalModel space, VariablePath namespacePath)
    {
        if (space.HoldsSomethingStrictlyBelow(namespacePath))
        {
            throw new SignalStoreValidationException($"'{namespacePath}' holds variables or namespaces: only an empty namespace moves to its own grain or back to its parent.");
        }
    }

    public static bool AlreadyRunsOnItsOwnGrain(this ChildPartitionsOfThePartition childPartitions, VariablePath namespacePath) =>
        childPartitions.ByNamespacePath.ContainsKey(namespacePath) || childPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath);

    public static void RejectANamespaceThatWasNotMovedToItsOwnGrain(this ChildPartitionsOfThePartition childPartitions, VariablePath namespacePath)
    {
        if (!childPartitions.ByNamespacePath.TryGetValue(namespacePath, out var childPartition)
            || childPartition.Value is not ChildPartitionOnItsOwnGrain
            || childPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath))
        {
            throw new SignalStoreValidationException($"'{namespacePath}' was not moved to its own grain by this grain, so it cannot be brought back here.");
        }
    }

    public static void RejectReleasingAPartitionThatHoldsSomething(this SpaceSignalModel space, VariablePath namespacePath, ChildPartitionsOfThePartition childPartitions)
    {
        space.RejectANamespaceThatHoldsSomething(namespacePath);
        if (!childPartitions.HasNoChildPartition)
        {
            throw new SignalStoreValidationException($"'{namespacePath}' holds namespaces running on their own grains: bring them back first.");
        }
    }
}
