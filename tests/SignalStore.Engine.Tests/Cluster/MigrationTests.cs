using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class MigrationTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath Quantity = Path("orders.quantita");
    static readonly VariablePath Doubled = Path("home.twice");
    static readonly VariablePath Copied = Path("home.copy");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    ISpaceGrain Root => _spaces.SpaceRoot(_spaceId);

    ISpaceNamespaceGrain OrdersGrain => cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, Orders));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_value_not_saved_yet_survives_the_move_to_another_silo()
    {
        await OrdersSavedOnlyOnDeactivation();
        var siloBefore = cluster.SiloRunning(OrdersGrain);
        await Write(7);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);

        Assert.Equal(new FloatValue(7), await ValueOf(Quantity));
        Assert.NotEqual(siloBefore, cluster.SiloRunning(OrdersGrain));
        Assert.Equal(new FloatValue(7), await SavedQuantity());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_value_the_storage_refused_during_the_move_survives_and_is_saved_on_the_other_silo()
    {
        await OrdersSavedOnlyOnDeactivation();
        var siloBefore = cluster.SiloRunning(OrdersGrain);
        await Write(7);
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(OrdersGrain, OutcomeOfAWrite.Refused);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);

        Assert.Equal(1, GrainStorageWithFailuresChosenByTheTest.NumberOfFailedWritesOf(OrdersGrain));
        Assert.Equal(new FloatValue(7), await ValueOf(Quantity));
        Assert.NotEqual(siloBefore, cluster.SiloRunning(OrdersGrain));
        await ClusterConditions.WaitUntil(async () => await SavedQuantity() is FloatValue(7), "the new activation saves what the previous one could not");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_value_survives_the_move_of_a_followed_grain_while_the_storage_keeps_refusing()
    {
        await OrdersSavedOnlyOnDeactivation();
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloatComputed(Doubled, "orders.quantita * 2", Quantity)], VariableConflictPolicy.Fail);
        await Write(7);
        await ClusterConditions.WaitUntil(async () => await ValueOf(Doubled) is FloatValue(14), "the root follows the orders");
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(OrdersGrain, OutcomeOfAWrite.Refused, OutcomeOfAWrite.Refused);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);
        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(GrainStorageWithFailuresChosenByTheTest.NumberOfFailedWritesOf(OrdersGrain) == 2), "the storage refuses the new activation too");

        Assert.Equal(new FloatValue(7), await ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_grain_that_moved_after_a_save_wrongly_reported_as_failed_still_saves()
    {
        await OrdersSavedOnlyOnDeactivation();
        await Write(7);
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(OrdersGrain, OutcomeOfAWrite.SavedButReportedAsFailed);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);
        await Write(8);
        await cluster.DeactivateAsync(OrdersGrain);

        Assert.Equal(1, GrainStorageWithFailuresChosenByTheTest.NumberOfFailedWritesOf(OrdersGrain));
        Assert.Equal(new FloatValue(8), await ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_value_survives_the_move_when_the_storage_never_answers()
    {
        await OrdersSavedOnlyOnDeactivation();
        await Write(7);
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(OrdersGrain, OutcomeOfAWrite.NeverAnswered);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);

        Assert.Equal(new FloatValue(7), await ValueOf(Quantity));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_grain_moves_while_the_grain_it_sends_messages_to_is_busy()
    {
        await OrdersSavedOnlyOnDeactivation();
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloatComputed(Doubled, "orders.quantita * 2", Quantity)], VariableConflictPolicy.Fail);
        var held = CallsHeldByTheTest.HoldTheNextCallOf(Root, nameof(ISpaceGrain.SetValuesPersistence));
        var busyRoot = _spaces.SetValuesPersistenceOfTheSpace(_spaceId, PersistValuesOnEveryChange.Instance).AsTask();
        await held.Started;
        await Write(8);
        await Write(9);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);

        Assert.Equal(new FloatValue(9), await ValueOf(Quantity));
        held.Release();
        await busyRoot;
        await ClusterConditions.WaitUntil(async () => await ValueOf(Doubled) is FloatValue(18), "the root receives the value sent while it was busy");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_does_not_stay_silent_when_its_namespace_is_removed_and_created_elsewhere()
    {
        await OrdersSavedOnlyOnDeactivation();
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var frames = _spaces.StreamValues(_spaceId, [Quantity], lifetime.Token).GetAsyncEnumerator(lifetime.Token);
        Assert.True(await frames.MoveNextAsync());

        await _spaces.RemoveNamespaces(_spaceId, [Orders]);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Quantity, 5)], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () =>
        {
            while (await frames.MoveNextAsync())
            {
            }
        });
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_ends_when_a_namespace_it_waits_for_moves_to_its_own_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var frames = _spaces.StreamValues(_spaceId, [Quantity], lifetime.Token).GetAsyncEnumerator(lifetime.Token);
        Assert.True(await frames.MoveNextAsync());

        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);

        await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () => await frames.MoveNextAsync());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_of_other_paths_goes_on_when_a_namespace_moves_to_its_own_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Copied, 1)], VariableConflictPolicy.Fail);
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var frames = _spaces.StreamValues(_spaceId, [Copied], lifetime.Token).GetAsyncEnumerator(lifetime.Token);
        Assert.True(await frames.MoveNextAsync());

        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.WriteValues(_spaceId, [new ValueWrite(Copied, new FloatValue(2), MeasuredNow.Instance)]);

        Assert.True(await frames.MoveNextAsync());
        Assert.Equal(new FloatValue(2), Assert.Single(Assert.IsType<ChangedValuesFrame>(frames.Current.Value).Changed).Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Computed_variables_and_effects_of_another_grain_keep_following_a_grain_that_moved()
    {
        await OrdersSavedOnlyOnDeactivation();
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Copied, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [
            SpaceGrainTestKit.NewFloatComputed(Doubled, "orders.quantita * 2", Quantity),
            SpaceGrainTestKit.NewEffect(Path("home.copiatore"), "home.copy = orders.quantita;", [Quantity], [Copied])], VariableConflictPolicy.Fail);

        await cluster.MigrateToTheOtherSilo(OrdersGrain);
        await Write(8);
        await WaitForTheRootToFollow(8);
        await cluster.MigrateToTheOtherSilo(Root);
        await Write(9);

        await WaitForTheRootToFollow(9);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_open_stream_goes_on_after_its_grain_moved()
    {
        await OrdersSavedOnlyOnDeactivation();
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var frames = _spaces.StreamValues(_spaceId, [Quantity], lifetime.Token).GetAsyncEnumerator(lifetime.Token);
        Assert.True(await frames.MoveNextAsync());

        await cluster.MigrateToTheOtherSilo(OrdersGrain);
        await Write(7);

        while (await frames.MoveNextAsync())
        {
            var changed = Assert.IsType<ChangedValuesFrame>(frames.Current.Value);
            if (changed.Changed.Any(static variable => variable.Value is FloatValue(7)))
            {
                return;
            }
        }

        Assert.Fail("The stream ended before the value written after the move.");
    }

    async Task OrdersSavedOnlyOnDeactivation()
    {
        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, PersistValuesOnlyOnDeactivation.Instance);
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Quantity, 1)], VariableConflictPolicy.Fail);
    }

    async Task Write(double value) => await _spaces.WriteValues(_spaceId, [new ValueWrite(Quantity, new FloatValue(value), MeasuredNow.Instance)]);

    Task WaitForTheRootToFollow(double quantity) =>
        ClusterConditions.WaitUntil(async () => Equals((await ValueOf(Doubled)).Value, new FloatValue(quantity * 2)) && Equals((await ValueOf(Copied)).Value, new FloatValue(quantity)), $"the root follows the quantity {quantity}");

    async Task<VariableValue> ValueOf(VariablePath path) => Assert.Single(await _spaces.GetVariables(_spaceId, [path])).Value;

    async Task<VariableValue> SavedQuantity() =>
        (await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName)).VariablesByPath[Quantity].Value;

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
