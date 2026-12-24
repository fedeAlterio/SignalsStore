using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Routing;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class ReplicasAcrossPartitionsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath Quantity = Path("orders.quantita");
    static readonly VariablePath Copied = Path("orders.letto");
    static readonly VariablePath CopyEffect = Path("orders.copy");
    static readonly VariablePath Total = Path("home.total");
    static readonly VariablePath Speed = Path("home.speed");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));
    VariableValue _totalRightAfterItWasAdded = new FloatValue(0);

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_of_the_root_follows_a_variable_of_a_namespace_grain()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();

        await Write(Quantity, 4);

        Assert.Equal(new FloatValue(6), _totalRightAfterItWasAdded);
        await ClusterConditions.WaitUntil(async () => (await ValueOf(Total)).Equals((VariableValue)new FloatValue(8)), "the total follows the new quantity");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_that_reads_another_grain_is_packaged_like_the_others()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();

        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(cluster.PackageStore.ComputedPackagesOf(_spaceId).Count == 1), "the total has its compiled package");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_of_a_namespace_grain_reads_a_variable_of_the_root()
    {
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 2)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Copied, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(CopyEffect, "orders.letto = home.speed;", [Speed], [Copied])], VariableConflictPolicy.Fail);

        await Write(Speed, 7);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(Copied)).Equals((VariableValue)new FloatValue(7)), "the effect of the orders grain copies the speed of the root");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_variable_another_grain_follows_is_rejected()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.RemoveVariables(_spaceId, [Quantity]));

        Assert.Contains("'orders.quantita' is read by scripts of another grain", rejection.Message);
        Assert.Equal(new FloatValue(3), await ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_script_using_a_missing_variable_of_another_grain_is_rejected()
    {
        await OrdersOnTheirOwnGrain();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.AddVariables(_spaceId, [NewFloatComputed(Total, "orders.quantita * 2", Quantity)], VariableConflictPolicy.Fail));

        Assert.Contains("orders.quantita", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_read_only_by_a_rejected_script_can_be_removed()
    {
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);
        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.AddVariables(_spaceId, [NewFloatComputed(Total, "orders.quantita * nothing", Quantity)], VariableConflictPolicy.Fail));

        await ClusterConditions.WaitUntil(async () => await IsRemoved(Quantity), "the owner knows that nobody reads the quantity");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_leaves_no_reader_behind()
    {
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);

        var checkedVariables = await _spaces.CheckVariablesWithoutAddingThem(_spaceId, [NewFloatComputed(Total, "orders.quantita * 2", Quantity)], VariableConflictPolicy.Fail);
        await _spaces.RemoveVariables(_spaceId, [Quantity]);

        Assert.Equal(new FloatValue(6), Assert.Single(checkedVariables).Value);
        Assert.Empty(await _spaces.GetVariables(_spaceId, [Quantity, Total]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_change_whose_delivery_failed_arrives_with_the_next_change()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();
        RefusalsOfTheMessagesBetweenPartitions.RefuseTheNextMessagesFrom(OrdersPartition, 1);

        await Write(Quantity, 4);
        await ClusterConditions.WaitUntil(() => RefusalsOfTheMessagesBetweenPartitions.HasRefusedEveryMessageAskedFrom(OrdersPartition), "the delivery of the first change is refused");
        await _spaces.AddVariables(_spaceId, [NewFloat(Path("orders.other"), 1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(Path("home.other"), "orders.other", Path("orders.other"))], VariableConflictPolicy.Fail);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(Total)).Equals((VariableValue)new FloatValue(8)), "the refused change reaches the root with the next message");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_replica_returns_to_the_value_its_owner_restored_after_a_restart()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();
        var savedOrders = await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName);
        await Write(Quantity, 4);
        await ClusterConditions.WaitUntil(async () => (await ValueOf(Total)).Equals((VariableValue)new FloatValue(8)), "the total follows the new quantity");

        await cluster.DeactivateAsync(OrdersGrain);
        await cluster.SeedTheSavedStateOf(OrdersGrain, SpacePartitionGrain.StateName, savedOrders with { CrossGrainEpoch = (await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName)).CrossGrainEpoch });
        await ValueOf(Quantity);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(Total)).Equals((VariableValue)new FloatValue(6)), "the total follows the quantity restored by the orders grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Grains_reading_each_other_while_both_change_do_not_wait_on_each_other()
    {
        var doubledSpeed = Path("orders.speed_doubled");
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 1)], VariableConflictPolicy.Fail);
        await SpaceWhoseRootTotalReadsTheOrdersGrain();
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(doubledSpeed, "home.speed * 2", Speed)], VariableConflictPolicy.Fail);

        await Task.WhenAll(Enumerable.Range(1, 20).SelectMany(value => new[] { Write(Speed, value), Write(Quantity, value) }));
        await Task.WhenAll(Write(Speed, 21), Write(Quantity, 21));

        await ClusterConditions.WaitUntil(async () => (await ValueOf(Total)).Equals((VariableValue)new FloatValue(42)) && (await ValueOf(doubledSpeed)).Equals((VariableValue)new FloatValue(42)), "both grains see the last value of the other");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_reader_that_restarts_asks_the_owner_for_the_current_values()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();
        var savedRoot = await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName);
        var staleReplica = savedRoot.ReplicasByPath[Quantity] with { Replicated = new ExistingReplicatedVariable(NewFloat(Quantity, 0).Definition, new FloatValue(100), DateTimeOffset.UnixEpoch), LastAppliedOrder = CrossGrainOrder.BeforeAnyMessage };

        await cluster.DeactivateAsync(Root);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, savedRoot with { ReplicasByPath = savedRoot.ReplicasByPath.SetItem(Quantity, staleReplica) });
        await Write(Quantity, 5);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(Total)).Equals((VariableValue)new FloatValue(10)), "the restarted root reads the quantity of the orders grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_the_last_script_reading_a_replica_stops_following_it()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();

        await _spaces.RemoveVariables(_spaceId, [Total]);

        await ClusterConditions.WaitUntil(async () => (await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName)).ConsumersByFollowedPath.IsEmpty, "the orders grain stops delivering the quantity");
        Assert.Empty((await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName)).ReplicasByPath);
        await _spaces.RemoveVariables(_spaceId, [Quantity]);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_of_the_root_writes_a_variable_of_a_namespace_grain()
    {
        var state = Path("orders.state");
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 0)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(state, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Path("home.sending"), "orders.state = home.speed * 10;", [Speed], [state])], VariableConflictPolicy.Fail);

        await Write(Speed, 3);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(state)).Equals((VariableValue)new FloatValue(30)), "the effect of the root writes the state of the orders grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_refused_remote_write_gives_way_to_the_newer_one_and_is_forgotten_once_delivered()
    {
        var state = Path("orders.state");
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 0)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(state, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Path("home.sending"), "orders.state = home.speed;", [Speed], [state])], VariableConflictPolicy.Fail);
        RefusalsOfTheMessagesBetweenPartitions.RefuseTheNextMessagesFrom(RootPartition, 1);

        await Write(Speed, 1);
        await ClusterConditions.WaitUntil(() => RefusalsOfTheMessagesBetweenPartitions.HasRefusedEveryMessageAskedFrom(RootPartition), "the first write is refused");
        await Write(Speed, 2);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(state)).Equals((VariableValue)new FloatValue(2)), "the latest write reaches the orders grain");
        await cluster.DeactivateAsync(Root);
        Assert.Empty((await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName)).PendingRemoteWritesByOwner);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_remote_write_made_while_an_older_one_is_being_refused_is_sent_right_after_the_refusal()
    {
        var state = Path("orders.state");
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 0)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(state, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Path("home.sending"), "orders.state = home.speed;", [Speed], [state])], VariableConflictPolicy.Fail);
        await Write(Speed, 1);
        await ClusterConditions.WaitUntil(async () => await ValueOf(state) is FloatValue(1), "the effect writes at the orders grain");
        var held = CallsHeldByTheTest.HoldTheNextCallOf(OrdersGrain, nameof(ISpacePartition.ReceiveTheMessagesOfAnotherPartition));
        RefusalsOfTheMessagesBetweenPartitions.RefuseTheNextMessagesFrom(RootPartition, 1);

        await Write(Speed, 2);
        await held.Started;
        await Write(Speed, 3);
        held.Release();

        await ClusterConditions.WaitUntil(async () => await ValueOf(state) is FloatValue(3), "the latest write reaches the orders grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_namespace_grain_holding_a_variable_another_grain_reads_is_rejected()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.RemoveNamespaces(_spaceId, [Orders]));

        Assert.Contains("orders.quantita", rejection.Message);
        Assert.Equal(new FloatValue(3), await ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_variable_is_rejected_while_the_follow_of_another_grain_is_on_its_way()
    {
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);
        RefusalsOfTheMessagesBetweenPartitions.RefuseTheNextMessagesFrom(RootPartition, 1);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(Total, "orders.quantita * 2", Quantity)], VariableConflictPolicy.Fail);
        await ClusterConditions.WaitUntil(() => RefusalsOfTheMessagesBetweenPartitions.HasRefusedEveryMessageAskedFrom(RootPartition), "the follow of the root is refused once");

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.RemoveVariables(_spaceId, [Quantity]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_write_back_to_the_value_the_writer_still_holds_reaches_the_owner()
    {
        var state = Path("orders.state");
        var echo = Path("home.eco");
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 5)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(state, 5)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(echo, "orders.state", state), NewEffect(Path("home.sending"), "orders.state = home.speed;", [Speed], [state])], VariableConflictPolicy.Fail);
        await ClusterConditions.WaitUntil(async () => (await ValueOf(echo)).Equals((VariableValue)new FloatValue(5)), "the root holds the state of the orders grain");
        RefusalsOfTheMessagesBetweenPartitions.RefuseTheNextMessagesFrom(OrdersPartition, 1);

        await Write(Speed, 7);
        await ClusterConditions.WaitUntil(async () => (await ValueOf(state)).Equals((VariableValue)new FloatValue(7)), "the orders grain takes the first write");
        await ClusterConditions.WaitUntil(() => RefusalsOfTheMessagesBetweenPartitions.HasRefusedEveryMessageAskedFrom(OrdersPartition), "the delivery of the new state to the root is refused");
        await Write(Speed, 5);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(state)).Equals((VariableValue)new FloatValue(5)), "the write back to the old value reaches the orders grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_whose_replica_its_owner_lost_runs_again_once_the_variable_is_back()
    {
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 0)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        var savedWithoutTheQuantity = await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName);
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Path("home.copy"), "home.speed = orders.quantita;", [Quantity], [Speed])], VariableConflictPolicy.Fail);
        await ClusterConditions.WaitUntil(async () => (await ValueOf(Speed)).Equals((VariableValue)new FloatValue(3)), "the effect copies the quantity");

        await cluster.DeactivateAsync(OrdersGrain);
        var savedWithTheQuantity = await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName);
        await cluster.SeedTheSavedStateOf(OrdersGrain, SpacePartitionGrain.StateName, savedWithoutTheQuantity with { CrossGrainEpoch = savedWithTheQuantity.CrossGrainEpoch, ConsumersByFollowedPath = savedWithTheQuantity.ConsumersByFollowedPath });
        await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders));
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 9)], VariableConflictPolicy.Overwrite);

        await ClusterConditions.WaitUntil(async () => (await ValueOf(Speed)).Equals((VariableValue)new FloatValue(9)), "the effect copies the quantity that came back");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_reader_restarted_before_its_stop_reached_the_owner_still_stops_following()
    {
        await SpaceWhoseRootTotalReadsTheOrdersGrain();
        RefusalsOfTheMessagesBetweenPartitions.RefuseTheNextMessagesFrom(RootPartition, 1);

        await _spaces.RemoveVariables(_spaceId, [Total]);
        await ClusterConditions.WaitUntil(() => RefusalsOfTheMessagesBetweenPartitions.HasRefusedEveryMessageAskedFrom(RootPartition), "the stop of the root is refused once");
        await cluster.DeactivateAsync(Root);
        await _spaces.GetTreeChildren(_spaceId, TheSpaceRoot.Instance);

        await ClusterConditions.WaitUntil(async () => (await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName)).ConsumersByFollowedPath.IsEmpty, "the orders grain stops delivering the quantity");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_removed_namespace_grain_stops_following_what_it_read()
    {
        await _spaces.AddVariables(_spaceId, [NewFloat(Speed, 2)], VariableConflictPolicy.Fail);
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Copied, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(CopyEffect, "orders.letto = home.speed;", [Speed], [Copied])], VariableConflictPolicy.Fail);
        await ClusterConditions.WaitUntil(async () => !(await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName)).ConsumersByFollowedPath.IsEmpty, "the root delivers the speed to the orders grain");

        await _spaces.RemoveNamespaces(_spaceId, [Orders]);

        await ClusterConditions.WaitUntil(async () => (await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName)).ConsumersByFollowedPath.IsEmpty, "the root stops delivering the speed");
        await _spaces.RemoveVariables(_spaceId, [Speed]);
    }

    SpacePartitionIdentity RootPartition => new TheRootPartition(_spaceId);

    SpacePartitionIdentity OrdersPartition => new TheNamespacePartition(_spaceId, Orders);

    ISpaceGrain Root => _spaces.SpaceRoot(_spaceId);

    ISpaceNamespaceGrain OrdersGrain => cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, Orders));


    async Task SpaceWhoseRootTotalReadsTheOrdersGrain()
    {
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewFloatComputed(Total, "orders.quantita * 2", Quantity)], VariableConflictPolicy.Fail);
        _totalRightAfterItWasAdded = await ValueOf(Total);
    }

    async Task OrdersOnTheirOwnGrain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
    }

    async Task Write(VariablePath path, double value) =>
        await _spaces.WriteValues(_spaceId, [new ValueWrite(path, new FloatValue(value), MeasuredNow.Instance)]);

    async Task<VariableValue> ValueOf(VariablePath path) =>
        Assert.Single(await _spaces.GetVariables(_spaceId, [path])).Value;

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);

    async Task<bool> IsRemoved(VariablePath path)
    {
        try
        {
            await _spaces.RemoveVariables(_spaceId, [path]);
            return true;
        }
        catch (SignalStoreValidationException)
        {
            return false;
        }
    }
}
