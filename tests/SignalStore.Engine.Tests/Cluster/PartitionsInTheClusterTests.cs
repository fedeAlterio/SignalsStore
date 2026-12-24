using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class PartitionsInTheClusterTests(SignalStoreTestCluster cluster)
{
    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_root_and_a_namespace_grain_answer_in_the_cluster()
    {
        var spaceId = Guid.NewGuid();
        var root = cluster.Client.GetGrain<ISpaceGrain>(spaceId);
        var orders = cluster.Client.GetGrain<ISpaceNamespaceGrain>(new TheNamespacePartition(spaceId, VariablePath.ParseOrThrow("orders")).GrainKey);

        await root.AddVariables([SpaceGrainTestKit.NewInteger(VariablePath.ParseOrThrow("home.pieces"), 3)], VariableConflictPolicy.Fail);

        var pieces = Assert.Single(await root.GetVariables([VariablePath.ParseOrThrow("home.pieces")]));
        Assert.Equal("home.pieces", pieces.Path.Text);
        Assert.Empty((await orders.GetChildPartitionRouting()).NamespacesOnTheirOwnGrain);
    }
}
