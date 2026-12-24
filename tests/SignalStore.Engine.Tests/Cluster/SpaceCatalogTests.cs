using Microsoft.Extensions.Logging.Abstractions;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Catalog;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class SpaceCatalogTests
{
    static readonly SpaceName Name = SpaceName.ParseOrThrow("villa-nord");
    static readonly VariablePath Orders = VariablePath.ParseOrThrow("orders");
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.quantita");
    static readonly VariablePath Total = VariablePath.ParseOrThrow("total");

    readonly SignalStoreTestCluster _cluster;
    readonly InMemorySpaceRegistry _registry = new();
    readonly SignalStoreSpaces _spaces;
    readonly SpaceCatalog _catalog;

    public SpaceCatalogTests(SignalStoreTestCluster cluster)
    {
        _cluster = cluster;
        _spaces = new SignalStoreSpaces(cluster.Client, new SpacePartitionDirectory(cluster.Client));
        _catalog = new SpaceCatalog(_registry, new CachedSpaceIds(), _spaces, TimeProvider.System, NullLogger<SpaceCatalog>.Instance);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Two_spaces_cannot_have_the_same_name()
    {
        await _catalog.Create(Name, CancellationToken.None);

        await Assert.ThrowsAsync<SpaceNameAlreadyUsedException>(async () => await _catalog.Create(Name, CancellationToken.None));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_a_space_empties_every_grain_and_frees_its_name()
    {
        var space = await _catalog.Create(Name, CancellationToken.None);
        await FillTheSpaceWithTheOrdersOnTheirOwnGrain(space.Id);

        await _catalog.Delete(Name, CancellationToken.None);
        var recreated = await _catalog.Create(Name, CancellationToken.None);

        Assert.NotEqual(space.Id, recreated.Id);
        await AssertNothingIsLeftOf(space.Id);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_a_space_that_does_not_exist_is_rejected() =>
        await Assert.ThrowsAsync<SpaceNotFoundException>(async () => await _catalog.Delete(Name, CancellationToken.None));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_interrupted_deletion_hides_the_space_and_is_finished_later()
    {
        var space = await _catalog.Create(Name, CancellationToken.None);
        await FillTheSpaceWithTheOrdersOnTheirOwnGrain(space.Id);
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(_spaces.SpaceRoot(space.Id), OutcomeOfAWrite.Refused);

        await Assert.ThrowsAnyAsync<Exception>(async () => await _catalog.Delete(Name, CancellationToken.None));
        await Assert.ThrowsAsync<SpaceNotFoundException>(async () => await _catalog.FindTheIdOrReject(Name, CancellationToken.None));
        await _catalog.FinishTheInterruptedDeletions(CancellationToken.None);

        Assert.Empty(await _registry.ListTheSpacesWhoseDeletionIsNotFinished(CancellationToken.None));
        await AssertNothingIsLeftOf(space.Id);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Deleting_again_a_space_whose_deletion_failed_finishes_it()
    {
        var space = await _catalog.Create(Name, CancellationToken.None);
        await FillTheSpaceWithTheOrdersOnTheirOwnGrain(space.Id);
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(_spaces.SpaceRoot(space.Id), OutcomeOfAWrite.Refused);
        await Assert.ThrowsAnyAsync<Exception>(async () => await _catalog.Delete(Name, CancellationToken.None));

        await _catalog.Delete(Name, CancellationToken.None);

        Assert.Empty(await _registry.ListTheSpacesWhoseDeletionIsNotFinished(CancellationToken.None));
        await AssertNothingIsLeftOf(space.Id);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_deleted_space_accepts_no_more_work()
    {
        var space = await _catalog.Create(Name, CancellationToken.None);
        await FillTheSpaceWithTheOrdersOnTheirOwnGrain(space.Id);

        await _catalog.Delete(Name, CancellationToken.None);

        await Assert.ThrowsAsync<SpaceDeletedException>(async () => await _spaces.AddVariables(space.Id, [SpaceGrainTestKit.NewFloat(Total, 3)], VariableConflictPolicy.Fail));
        await Assert.ThrowsAsync<SpaceDeletedException>(async () => await _spaces.AddVariables(space.Id, [SpaceGrainTestKit.NewFloat(Quantity, 3)], VariableConflictPolicy.Fail));
        await Assert.ThrowsAsync<SpaceDeletedException>(async () => await _spaces.SetNamespaces(space.Id, [new NewNamespace(Orders, "")]));
        await Assert.ThrowsAsync<SpaceDeletedException>(async () => await _spaces.SpaceRoot(space.Id).GetFunctions());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_streams_of_a_deleted_space_end()
    {
        var space = await _catalog.Create(Name, CancellationToken.None);
        await FillTheSpaceWithTheOrdersOnTheirOwnGrain(space.Id);
        await using var stream = _spaces.StreamValues(space.Id, [Quantity, Total], CancellationToken.None).GetAsyncEnumerator();
        await stream.MoveNextAsync();

        await _catalog.Delete(Name, CancellationToken.None);

        var reason = await Record.ExceptionAsync(async () =>
        {
            while (await stream.MoveNextAsync())
            {
            }
        });

        Assert.True(reason is SpaceDeletedException or PathOwnedByAnotherPartitionException, $"The stream ended with: {reason}");
    }

    async Task FillTheSpaceWithTheOrdersOnTheirOwnGrain(Guid spaceId)
    {
        await _spaces.SetNamespaces(spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(spaceId, Orders);
        await _spaces.AddVariables(spaceId, [SpaceGrainTestKit.NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(spaceId, [SpaceGrainTestKit.NewFloatComputed(Total, "orders.quantita * 2", Quantity), SpaceGrainTestKit.NewFloat(VariablePath.ParseOrThrow("setpoint"), 1)], VariableConflictPolicy.Fail);
        await _spaces.SpaceRoot(spaceId).SetAction(ActionDefinition.Create(ActionName.ParseOrThrow("Raise"), [], [], [VariablePath.ParseOrThrow("setpoint")], UnguardedAction.Instance, EveryInvocationRuns.Instance, "setpoint = setpoint + 1;"));
    }

    async Task AssertNothingIsLeftOf(Guid spaceId)
    {
        var root = await _cluster.ReadTheSavedStateOf<SpaceGrainState>(_spaces.SpaceRoot(spaceId), SpacePartitionGrain.StateName);
        var orders = await _cluster.ReadTheSavedStateOf<SpaceGrainState>(_cluster.Client.GetGrain<ISpaceNamespaceGrain>(new TheNamespacePartition(spaceId, Orders).GrainKey), SpacePartitionGrain.StateName);
        Assert.Empty(root.VariablesByPath);
        Assert.Empty(root.NamespacesByPath);
        Assert.Empty(root.ActionsByName);
        Assert.Empty(root.ChildPartitions.ByNamespacePath);
        Assert.Empty(orders.VariablesByPath);
        Assert.Empty(orders.NamespacesByPath);
        Assert.Empty(await _cluster.PartitionRegistry.ListPartitionsOf(spaceId, CancellationToken.None));
        await Assert.ThrowsAsync<SpaceDeletedException>(async () => await _spaces.GetVariables(spaceId, [Quantity, Total]));
    }
}
