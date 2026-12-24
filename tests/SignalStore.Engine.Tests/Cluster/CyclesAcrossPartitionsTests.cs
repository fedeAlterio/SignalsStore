using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class CyclesAcrossPartitionsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath Batches = Path("parcels");
    static readonly VariablePath RootTotal = Path("home.total");
    static readonly VariablePath OrderQuantity = Path("orders.quantita");
    static readonly VariablePath BatchSize = Path("parcels.dimensione");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_cycle_of_computed_across_two_grains_is_rejected()
    {
        await NamespacesOnTheirOwnGrain(Orders);
        await _spaces.AddVariables(_spaceId, [NewFloat(OrderQuantity, 1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(RootTotal, "orders.quantita * 2", OrderQuantity)], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await _spaces.AddVariables(_spaceId, [NewFloatComputed(OrderQuantity, "home.total + 1", RootTotal)], VariableConflictPolicy.Overwrite));

        Assert.Contains("cycle", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_cycle_of_computed_across_three_grains_is_rejected()
    {
        await NamespacesOnTheirOwnGrain(Orders, Batches);
        await _spaces.AddVariables(_spaceId, [NewFloat(BatchSize, 1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(OrderQuantity, "parcels.dimensione * 2", BatchSize)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(RootTotal, "orders.quantita * 2", OrderQuantity)], VariableConflictPolicy.Fail);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await _spaces.AddVariables(_spaceId, [NewFloatComputed(BatchSize, "home.total + 1", RootTotal)], VariableConflictPolicy.Overwrite));

        Assert.Contains("cycle", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_chain_of_computed_across_grains_without_a_cycle_is_accepted()
    {
        await NamespacesOnTheirOwnGrain(Orders, Batches);
        await _spaces.AddVariables(_spaceId, [NewFloat(BatchSize, 1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(OrderQuantity, "parcels.dimensione * 2", BatchSize)], VariableConflictPolicy.Fail);

        await _spaces.AddVariables(_spaceId, [NewFloatComputed(RootTotal, "orders.quantita * 2", OrderQuantity)], VariableConflictPolicy.Fail);
    }

    async Task NamespacesOnTheirOwnGrain(params VariablePath[] namespaces)
    {
        await _spaces.SetNamespaces(_spaceId, [.. namespaces.Select(static path => new NewNamespace(path, ""))]);
        foreach (var path in namespaces)
        {
            await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, path);
        }
    }

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
