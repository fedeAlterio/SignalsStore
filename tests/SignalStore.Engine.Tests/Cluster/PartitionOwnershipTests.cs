using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class PartitionOwnershipTests(SignalStoreTestCluster cluster)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_call_for_a_path_owned_elsewhere_is_rejected()
    {
        var spaceId = Guid.NewGuid();
        var root = cluster.Client.GetGrain<ISpaceGrain>(spaceId);
        var orders = cluster.Client.GetGrain<ISpaceNamespaceGrain>(new TheNamespacePartition(spaceId, Path("orders")).GrainKey);
        await root.SetNamespaces([new NewNamespace(Path("orders"), "")]);
        await root.MoveNamespaceToItsOwnGrain(Path("orders"));

        var rejection = await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () =>
            await orders.AddVariables([SpaceGrainTestKit.NewInteger(Path("home.pieces"), 3)], VariableConflictPolicy.Fail));
        await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () => await orders.GetVariables([Path("orders")]));
        await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () => await orders.GetTreeChildren(TheSpaceRoot.Instance));

        Assert.Contains("'home.pieces'", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_grain_answers_for_the_paths_below_its_namespace()
    {
        var spaceId = Guid.NewGuid();
        var root = cluster.Client.GetGrain<ISpaceGrain>(spaceId);
        var orders = cluster.Client.GetGrain<ISpaceNamespaceGrain>(new TheNamespacePartition(spaceId, Path("orders")).GrainKey);
        await root.SetNamespaces([new NewNamespace(Path("orders"), "")]);
        await root.MoveNamespaceToItsOwnGrain(Path("orders"));

        await orders.AddVariables([SpaceGrainTestKit.NewInteger(Path("orders.o1.pieces"), 3)], VariableConflictPolicy.Fail);

        Assert.Equal(Path("orders.o1"), Assert.IsType<NamespaceInTheTree>(Assert.Single(await orders.GetTreeChildren(new TheNamespaceAt(Path("orders")))).Value).Definition.Path);
        Assert.Equal(ChildPartitionRouting.Empty.NamespacesOnTheirOwnGrain, (await orders.GetChildPartitionRouting()).NamespacesOnTheirOwnGrain);
    }

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
