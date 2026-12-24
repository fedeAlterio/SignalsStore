using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Tree.Helpers;
using SignalStore.Engine.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    bool OwnsEveryPath => PartitionIdentity.Value is TheRootPartition && ChildPartitions.HasNoChildPartition;

    void RejectNewVariablesOwnedByAnotherPartition(IReadOnlyList<NewVariable> variables) =>
        RejectPathsOwnedByAnotherPartition(variables, static variable => variable.Path);

    void RejectWritesOwnedByAnotherPartition(IReadOnlyList<ValueWrite> writes) =>
        RejectPathsOwnedByAnotherPartition(writes, static write => write.Path);

    void RejectPathsOwnedByAnotherPartition(IReadOnlyList<VariablePath> paths) =>
        RejectPathsOwnedByAnotherPartition(paths, static path => path);

    void RejectPathsOwnedByAnotherPartition<TItem>(IReadOnlyList<TItem> items, Func<TItem, VariablePath> pathOf)
    {
        if (OwnsEveryPath)
        {
            return;
        }

        foreach (var item in items)
        {
            RejectAPathOwnedByAnotherPartition(pathOf(item));
        }
    }

    void RejectRemovingAVariableAnotherPartitionReads(IEnumerable<VariablePath> paths)
    {
        foreach (var path in paths)
        {
            if (_followedVariables.IsFollowedByAnotherPartition(path) && _space.HasVariable(path))
            {
                throw new SignalStoreValidationException($"'{path}' is read by scripts of another grain of the space: remove those scripts first.");
            }
        }
    }

    void RejectAPathOwnedByAnotherPartition(VariablePath path)
    {
        if (!OwnsThePath(path))
        {
            throw new PathOwnedByAnotherPartitionException($"'{path}'");
        }
    }

    void RejectChildrenOwnedByAnotherPartition(TreeParent parent)
    {
        if (!OwnsTheChildrenOf(parent))
        {
            throw new PathOwnedByAnotherPartitionException(parent.DescribeWhereTheChildrenAre());
        }
    }

    bool OwnsTheChildrenOf(TreeParent parent) =>
        PartitionIdentity.OwnsTheChildrenOf(ChildPartitionRouting, parent)
        && !(parent.Value is TheNamespaceAt parentNamespace && IsAtOrBelowANamespaceMovingToItsOwnGrain(parentNamespace.Path));

    bool IsStrictlyBelowANamespaceMovingToItsOwnGrain(VariablePath path)
    {
        foreach (var movingNamespace in _childPartitionRouting.NamespacesMovingToTheirOwnGrainOf(ChildPartitions))
        {
            if (path.IsStrictlyBelow(movingNamespace))
            {
                return true;
            }
        }

        return false;
    }

    bool IsAtOrBelowANamespaceMovingToItsOwnGrain(VariablePath path) =>
        ChildPartitions.IsMovingToItsOwnGrain(path) || IsStrictlyBelowANamespaceMovingToItsOwnGrain(path);

    bool OwnsThePath(VariablePath path) =>
        PartitionIdentity.OwnsPath(ChildPartitionRouting, path) && !IsStrictlyBelowANamespaceMovingToItsOwnGrain(path);
}
