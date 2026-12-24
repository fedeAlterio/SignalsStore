using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class ChecksDuringEffectRunsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = VariablePath.ParseOrThrow("orders");
    static readonly VariablePath Quantity = VariablePath.ParseOrThrow("orders.quantity");
    static readonly VariablePath Command = VariablePath.ParseOrThrow("room1.command");
    static readonly VariablePath CreatedByTheEffect = VariablePath.ParseOrThrow("batches.size");
    static readonly VariablePath Handled = VariablePath.ParseOrThrow("room1.handled");
    const string CreateThenDeleteAfterWritingToTheOrders = """
        if (room1.command == 1)
        {
            await Platform.EnsureVariableAsync("batches.size", new VariableCreationSettings { InitialValue = VariableValue.Float(5) });
        }
        else if (room1.command == 2)
        {
            await Platform.WriteAsync("orders.quantity", 3);
            await Platform.DeleteAsync("batches.size");
        }
        room1.handled = room1.command;
        """;

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    ISpaceNamespaceGrain OrdersGrain => cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, Orders));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_goes_on_when_an_effect_deletes_the_variable_it_would_replace()
    {
        await SpaceWhoseEffectCreatedAVariable();
        var writeOfTheEffect = CallsHeldByTheTest.HoldTheNextCallOf(OrdersGrain, nameof(ISpacePartition.WriteValues));
        await Order(2);
        await writeOfTheEffect.Started;
        var walkOfTheCheck = CallsHeldByTheTest.HoldTheNextCallOf(OrdersGrain, nameof(ISpacePartition.WalkUpstreamOf));

        var check = _spaces.CheckVariablesWithoutAddingThem(_spaceId, [NewFloatComputed(CreatedByTheEffect, "orders.quantity * 2", Quantity)], VariableConflictPolicy.Overwrite).AsTask();
        await walkOfTheCheck.Started;
        writeOfTheEffect.Release();
        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(!IsInTheIndex(CreatedByTheEffect)), "the effect deletes the variable while the check waits");
        walkOfTheCheck.Release();

        Assert.Equal(CreatedByTheEffect, Assert.Single(await check).Path);
    }

    async Task SpaceWhoseEffectCreatedAVariable()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 3), NewFloat(Command, 0), NewFloat(Handled, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(VariablePath.ParseOrThrow("room1.creator"), CreateThenDeleteAfterWritingToTheOrders, [Command], [Handled])], VariableConflictPolicy.Fail);
        await Order(1);
        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(IsInTheIndex(CreatedByTheEffect)), "the effect creates its variable");
    }

    async Task Order(double command) => await _spaces.WriteValues(_spaceId, [new ValueWrite(Command, new FloatValue(command), MeasuredNow.Instance)]);

    bool IsInTheIndex(VariablePath path) => cluster.VariableIndex.RowsOf(_spaceId).Any(row => row.Path == path);
}
