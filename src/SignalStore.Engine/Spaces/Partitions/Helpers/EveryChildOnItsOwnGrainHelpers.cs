using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions.Dtos;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class EveryChildOnItsOwnGrainHelpers
{
    public static void RejectANamespaceThatAlreadyHasChildren(this SpaceSignalModel space, VariablePath namespacePath)
    {
        if (space.HoldsSomethingStrictlyBelow(namespacePath))
        {
            throw new SignalStoreValidationException($"'{namespacePath}' already holds variables or namespaces: only a namespace without children can run every child on its own grain.");
        }
    }

    public static void RejectVariablesDirectlyBelowANamespaceWhoseEveryChildRunsOnItsOwnGrain(this ChildPartitionsOfThePartition childPartitions, IEnumerable<VariablePath> variablePaths)
    {
        if (childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.IsEmpty)
        {
            return;
        }

        foreach (var path in variablePaths)
        {
            if (childPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(path))
            {
                throw new SignalStoreValidationException($"Every child of '{path.Parent}' runs on its own grain, so '{path}' cannot be a variable: create a namespace there.");
            }
        }
    }
}
