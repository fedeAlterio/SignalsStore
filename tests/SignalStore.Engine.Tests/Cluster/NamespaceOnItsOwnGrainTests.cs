using System.Collections.Immutable;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions.Dtos;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class NamespaceOnItsOwnGrainTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");

    readonly Guid _spaceId = Guid.NewGuid();

    ISpaceGrain Root => cluster.Client.GetGrain<ISpaceGrain>(_spaceId);

    ISpaceNamespaceGrain OrdersGrain => GrainOf(Orders);

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_empty_namespace_moves_to_its_own_grain_and_holds_new_variables()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "Orders aperti")]);

        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1.pieces"), 3)], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () =>
            await Root.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o2"), 1)], VariableConflictPolicy.Fail));
        Assert.Equal("Orders aperti", Assert.IsType<NamespaceInTheTree>(Assert.Single(await Root.GetTreeChildren(TheSpaceRoot.Instance)).Value).Definition.Description);
        Assert.Equal(Path("orders.o1"), Assert.IsType<NamespaceInTheTree>(Assert.Single(await OrdersGrain.GetTreeChildren(new TheNamespaceAt(Orders))).Value).Definition.Path);
        Assert.Contains(Orders, await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_that_holds_something_cannot_move()
    {
        await Root.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await Root.MoveNamespaceToItsOwnGrain(Orders));

        Assert.Empty((await Root.GetChildPartitionRouting()).NamespacesOnTheirOwnGrain);
        Assert.Single(await Root.GetVariables([Path("orders.o1")]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_brought_back_is_owned_by_its_parent_again()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        await Root.MoveNamespaceToItsOwnGrain(Orders);

        await Root.BringNamespaceBackToItsParentGrain(Orders);
        await Root.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail);

        Assert.Single(await Root.GetVariables([Path("orders.o1")]));
        await Assert.ThrowsAsync<NamespaceNotOnItsOwnGrainException>(async () => await OrdersGrain.GetTreeChildren(new TheNamespaceAt(Orders)));
        Assert.DoesNotContain(Orders, await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_with_content_cannot_be_brought_back()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await Root.BringNamespaceBackToItsParentGrain(Orders));

        Assert.Contains(Orders, (await Root.GetChildPartitionRouting()).NamespacesOnTheirOwnGrain);
        Assert.Single(await OrdersGrain.GetVariables([Path("orders.o1")]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_move_interrupted_after_the_child_is_established_completes_when_the_parent_activates()
    {
        var ordersDefinition = NamespaceDefinition.Create(Orders, "", CreatedByTheEditor.Instance);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, new SpaceGrainState
        {
            NamespacesByPath = ImmutableDictionary<VariablePath, NamespaceDefinition>.Empty.Add(Orders, ordersDefinition),
            ChildPartitions = ChildPartitionsOfThePartition.None.WithTheNamespaceMovingToItsOwnGrain(Orders, ValuesPersistenceInUse.DefaultOfASpace)
        });
        await cluster.PartitionRegistry.RegisterPartitions(_spaceId, [Orders], CancellationToken.None);
        await OrdersGrain.EstablishAsTheGrainOfItsNamespace([ordersDefinition], new SpaceFunctionsAtAVersion(FunctionCatalogVersion.First, ImmutableDictionary<FunctionName, SpaceFunctionDefinition>.Empty), ValuesPersistenceAtAVersion.FirstGiven(ValuesPersistenceInUse.DefaultOfASpace));

        await ClusterConditions.WaitUntil(async () => (await Root.GetChildPartitionRouting()).NamespacesOnTheirOwnGrain.Contains(Orders), "the parent completes the move after its activation");

        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_move_interrupted_after_the_child_is_established_completes_when_the_child_activates_first()
    {
        var ordersDefinition = NamespaceDefinition.Create(Orders, "", CreatedByTheEditor.Instance);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, new SpaceGrainState
        {
            NamespacesByPath = ImmutableDictionary<VariablePath, NamespaceDefinition>.Empty.Add(Orders, ordersDefinition),
            ChildPartitions = ChildPartitionsOfThePartition.None.WithTheNamespaceMovingToItsOwnGrain(Orders, ValuesPersistenceInUse.DefaultOfASpace)
        });
        await cluster.PartitionRegistry.RegisterPartitions(_spaceId, [Orders], CancellationToken.None);
        await OrdersGrain.EstablishAsTheGrainOfItsNamespace([ordersDefinition], new SpaceFunctionsAtAVersion(FunctionCatalogVersion.First, ImmutableDictionary<FunctionName, SpaceFunctionDefinition>.Empty), ValuesPersistenceAtAVersion.FirstGiven(ValuesPersistenceInUse.DefaultOfASpace));
        await cluster.DeactivateAsync(OrdersGrain);

        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail);
        await ClusterConditions.WaitUntil(async () => (await Root.GetChildPartitionRouting()).NamespacesOnTheirOwnGrain.Contains(Orders), "the parent completes the move");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_move_interrupted_before_the_child_is_established_is_cancelled_when_the_parent_activates()
    {
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, new SpaceGrainState
        {
            NamespacesByPath = ImmutableDictionary<VariablePath, NamespaceDefinition>.Empty.Add(Orders, NamespaceDefinition.Create(Orders, "", CreatedByTheEditor.Instance)),
            ChildPartitions = ChildPartitionsOfThePartition.None.WithTheNamespaceMovingToItsOwnGrain(Orders, ValuesPersistenceInUse.DefaultOfASpace)
        });
        await cluster.PartitionRegistry.RegisterPartitions(_spaceId, [Orders], CancellationToken.None);

        var routing = await Root.GetChildPartitionRouting();
        await Root.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail);

        Assert.Empty(routing.NamespacesOnTheirOwnGrain);
        Assert.DoesNotContain(Orders, await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_grain_not_established_rejects_operations() =>
        await Assert.ThrowsAsync<NamespaceNotOnItsOwnGrainException>(async () =>
            await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_directory_finds_an_owner_two_levels_down()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await OrdersGrain.SetNamespaces([new NewNamespace(Path("orders.o1"), "")]);
        await OrdersGrain.MoveNamespaceToItsOwnGrain(Path("orders.o1"));
        var directory = new SpacePartitionDirectory(cluster.Client);

        Assert.Equal(new TheNamespacePartition(_spaceId, Path("orders.o1")), (await directory.FindThePartitionOwning(_spaceId, Path("orders.o1.state"))).Value);
        Assert.Equal(new TheNamespacePartition(_spaceId, Orders), (await directory.FindThePartitionOwning(_spaceId, Path("orders.o1"))).Value);
        Assert.Equal(new TheRootPartition(_spaceId), (await directory.FindThePartitionOwning(_spaceId, Orders)).Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stale_route_reaches_the_new_owner_with_one_retry()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        var directory = new SpacePartitionDirectory(cluster.Client);
        Assert.Equal(new TheRootPartition(_spaceId), (await directory.FindThePartitionOwning(_spaceId, Path("orders.o1"))).Value);

        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await directory.CallThePartitionOwning(_spaceId, Path("orders.o1"), partition =>
            partition.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1"), 1)], VariableConflictPolicy.Fail));

        Assert.Single(await OrdersGrain.GetVariables([Path("orders.o1")]));
    }

    ISpaceNamespaceGrain GrainOf(VariablePath namespacePath) =>
        cluster.Client.GetGrain<ISpaceNamespaceGrain>(new TheNamespacePartition(_spaceId, namespacePath).GrainKey);

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
