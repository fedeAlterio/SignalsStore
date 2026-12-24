using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Tests.Partitions;

public sealed class ChildPartitionRoutingTests
{
    static readonly Guid SpaceId = Guid.NewGuid();
    static readonly ChildPartitionRouting OrdersOnTheirOwnGrain = new([Path("home.orders")], []);
    static readonly ChildPartitionRouting EveryBatchOnItsOwnGrain = new([], [Path("parcels")]);

    [Fact]
    public void A_path_strictly_below_a_namespace_on_its_own_grain_is_held_by_that_grain()
    {
        Assert.Equal(Path("home.orders"), OrdersOnTheirOwnGrain.PartitionRootHolding(Path("home.orders.o1.state")));
        Assert.Null(OrdersOnTheirOwnGrain.PartitionRootHolding(Path("home.orders")));
        Assert.Null(OrdersOnTheirOwnGrain.PartitionRootHolding(Path("home.orders_old.o1")));
        Assert.Null(OrdersOnTheirOwnGrain.PartitionRootHolding(Path("home.pieces")));
    }

    [Fact]
    public void Each_child_of_a_namespace_whose_every_child_runs_on_its_own_grain_is_held_by_its_own_grain()
    {
        Assert.Equal(Path("parcels.l7"), EveryBatchOnItsOwnGrain.PartitionRootHolding(Path("parcels.l7.peso")));
        Assert.Equal(Path("parcels.l7"), EveryBatchOnItsOwnGrain.PartitionRootHolding(Path("parcels.l7.fasi.taglio")));
        Assert.Null(EveryBatchOnItsOwnGrain.PartitionRootHolding(Path("parcels.l7")));
        Assert.Null(EveryBatchOnItsOwnGrain.PartitionRootHolding(Path("parcels")));
    }

    [Fact]
    public void A_partition_owns_the_paths_strictly_below_its_namespace_that_no_child_partition_holds()
    {
        SpacePartitionIdentity root = new TheRootPartition(SpaceId);
        SpacePartitionIdentity orders = new TheNamespacePartition(SpaceId, Path("home.orders"));

        Assert.True(root.OwnsPath(OrdersOnTheirOwnGrain, Path("home.orders")));
        Assert.False(root.OwnsPath(OrdersOnTheirOwnGrain, Path("home.orders.o1")));
        Assert.True(orders.OwnsPath(ChildPartitionRouting.Empty, Path("home.orders.o1")));
        Assert.False(orders.OwnsPath(ChildPartitionRouting.Empty, Path("home.orders")));
        Assert.False(orders.OwnsPath(ChildPartitionRouting.Empty, Path("home.pieces")));
    }

    [Fact]
    public void The_children_of_a_namespace_on_its_own_grain_belong_to_that_grain()
    {
        SpacePartitionIdentity root = new TheRootPartition(SpaceId);
        SpacePartitionIdentity orders = new TheNamespacePartition(SpaceId, Path("home.orders"));

        Assert.True(root.OwnsTheChildrenOf(OrdersOnTheirOwnGrain, TheSpaceRoot.Instance));
        Assert.True(root.OwnsTheChildrenOf(OrdersOnTheirOwnGrain, new TheNamespaceAt(Path("home"))));
        Assert.False(root.OwnsTheChildrenOf(OrdersOnTheirOwnGrain, new TheNamespaceAt(Path("home.orders"))));
        Assert.True(orders.OwnsTheChildrenOf(ChildPartitionRouting.Empty, new TheNamespaceAt(Path("home.orders"))));
        Assert.True(orders.OwnsTheChildrenOf(ChildPartitionRouting.Empty, new TheNamespaceAt(Path("home.orders.o1"))));
        Assert.False(orders.OwnsTheChildrenOf(ChildPartitionRouting.Empty, new TheNamespaceAt(Path("home"))));
        Assert.False(orders.OwnsTheChildrenOf(ChildPartitionRouting.Empty, TheSpaceRoot.Instance));
    }

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
