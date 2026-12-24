using System.Collections.Immutable;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.Partitions.Dtos;
using SignalStore.Engine.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Spaces.Partitions;

public sealed class ChildPartitionRoutingOfTheSavedChildren
{
    ChildPartitionsOfThePartition _childPartitionsTheRoutingComesFrom = ChildPartitionsOfThePartition.None;
    ChildPartitionRouting _routing = ChildPartitionRouting.Empty;
    ImmutableArray<VariablePath> _namespacesMovingToTheirOwnGrain = [];

    public ChildPartitionRouting RoutingOf(ChildPartitionsOfThePartition childPartitions)
    {
        DeriveFrom(childPartitions);
        return _routing;
    }

    public ImmutableArray<VariablePath> NamespacesMovingToTheirOwnGrainOf(ChildPartitionsOfThePartition childPartitions)
    {
        DeriveFrom(childPartitions);
        return _namespacesMovingToTheirOwnGrain;
    }

    void DeriveFrom(ChildPartitionsOfThePartition childPartitions)
    {
        if (ReferenceEquals(childPartitions, _childPartitionsTheRoutingComesFrom))
        {
            return;
        }

        _routing = childPartitions.RoutingOfTheChildPartitions();
        _namespacesMovingToTheirOwnGrain = [.. childPartitions.NamespacesMovingToTheirOwnGrain];
        _childPartitionsTheRoutingComesFrom = childPartitions;
    }
}
