using SignalStore.Contracts.Definitions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions.Dtos;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.VariableIndex.Dtos;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class VariableIndexTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Speed = VariablePath.ParseOrThrow("room1.speed");
    static readonly VariablePath Double = VariablePath.ParseOrThrow("room1.double");
    static readonly VariablePath Orders = VariablePath.ParseOrThrow("orders");
    static readonly VariablePath Order = VariablePath.ParseOrThrow("orders.o1");

    readonly Guid _spaceId = Guid.NewGuid();

    ISpaceGrain Root => cluster.Client.GetGrain<ISpaceGrain>(_spaceId);

    ISpaceNamespaceGrain OrdersGrain => cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, Orders));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task New_variables_are_in_the_index_when_the_call_answers()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1) with { Description = "Fan SPEED", Tags = ["Drive"] }, SpaceGrainTestKit.NewFloatComputed(Double, "room1.speed * 2", Speed));

        var rows = cluster.VariableIndex.RowsOf(_spaceId);

        Assert.Equal([Double, Speed], rows.Select(static row => row.Path));
        Assert.Equal([VariableKindName.Computed, VariableKindName.Plain], rows.Select(static row => row.Kind));
        Assert.Equal(["float", "float"], rows.Select(static row => row.TypeName));
        Assert.Equal("room1.speed\nfan speed\ndrive", rows[1].SearchText);
        Assert.Equal(["drive"], rows[1].Tags);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_change_of_value_does_not_write_the_index()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1));
        var writesBefore = cluster.VariableIndex.NumberOfWritesOf(_spaceId);

        await Root.WriteValues([new ValueWrite(Speed, new SignalStore.Contracts.Values.FloatValue(5), MeasuredNow.Instance)]);

        Assert.Equal(writesBefore, cluster.VariableIndex.NumberOfWritesOf(_spaceId));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_new_description_replaces_the_searched_text()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1));

        await Root.ChangeMetadata([new VariableMetadataChange(Speed, "Set point", ["stove"])]);

        Assert.Equal("room1.speed\nset point\nstove", Assert.Single(cluster.VariableIndex.RowsOf(_spaceId)).SearchText);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removed_variables_and_namespaces_leave_the_index()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1), SpaceGrainTestKit.NewInteger(Order, 1), SpaceGrainTestKit.NewInteger(VariablePath.ParseOrThrow("total"), 1));

        await Root.RemoveVariables([Speed]);
        await Root.RemoveNamespaces([Orders]);

        Assert.Equal("total", Assert.Single(cluster.VariableIndex.RowsOf(_spaceId)).Path.Text);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Namespaces_are_indexed_once_by_the_grain_that_defines_them()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "To deliver")]);
        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(VariablePath.ParseOrThrow("orders.o1.total"), 1)], VariableConflictPolicy.Fail);
        var whileTheyExist = cluster.VariableIndex.NamespacesOf(_spaceId);

        await OrdersGrain.RemoveNamespaces([Order]);
        var afterTheRemoval = cluster.VariableIndex.NamespacesOf(_spaceId);
        await Root.RemoveNamespaces([Orders]);

        Assert.Equal([Orders, Order], whileTheyExist.Select(static found => found.Path));
        Assert.Equal("orders\nto deliver", whileTheyExist[0].SearchText);
        Assert.Equal([Orders], afterTheRemoval.Select(static found => found.Path));
        Assert.Empty(cluster.VariableIndex.NamespacesOf(_spaceId));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Text_that_Postgres_cannot_store_is_cleaned()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1) with { Description = "a\0b\ud800c", Tags = ["x\0y"] });

        var row = Assert.Single(cluster.VariableIndex.RowsOf(_spaceId));

        Assert.Equal("room1.speed\nab\ufffdc\nxy", row.SearchText);
        Assert.Equal(["xy"], row.Tags);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_refused_write_of_the_index_does_not_fail_the_call_and_is_repeated_at_the_next_wake_up()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1));
        cluster.VariableIndex.RefuseTheNextWritesOf(_spaceId, 1);

        await Add(SpaceGrainTestKit.NewFloat(Double, 1));
        var rowsAfterTheFailure = cluster.VariableIndex.RowsOf(_spaceId);
        await WakeUp(Root);

        Assert.Equal([Speed], rowsAfterTheFailure.Select(static row => row.Path));
        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(cluster.VariableIndex.RowsOf(_spaceId).Count == 2), "the repeated write of the index");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task What_was_still_to_index_survives_a_new_activation()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1), SpaceGrainTestKit.NewFloat(Double, 1));
        cluster.VariableIndex.RefuseTheNextWritesOf(_spaceId, 1);
        await Root.RemoveVariables([Double]);

        await cluster.DeactivateAsync(Root);
        await Root.GetVariables([Speed]);

        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(cluster.VariableIndex.RowsOf(_spaceId).Count == 1), "the write of the index left by the earlier activation");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_space_saved_before_the_index_existed_is_indexed_once_when_it_starts()
    {
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1));
        await cluster.DeactivateAsync(Root);
        var saved = await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName);
        var indexed = Guid.NewGuid();
        var olderSpace = cluster.Client.GetGrain<ISpaceGrain>(indexed);
        await cluster.SeedTheSavedStateOf(olderSpace, SpacePartitionGrain.StateName, saved with { TreePathsStillToIndex = new SpaceGrainState().TreePathsStillToIndex });

        await olderSpace.GetVariables([Speed]);

        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(cluster.VariableIndex.RowsOf(indexed).Count == 1), "the first write of the index");
        await ClusterConditions.WaitUntil(async () => (await cluster.ReadTheSavedStateOf<SpaceGrainState>(olderSpace, SpacePartitionGrain.StateName)).TreePathsStillToIndex.Value is NoTreePathToIndex, "the saved note that nothing is left to index");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_activation_that_cannot_save_before_indexing_still_completes_its_moves()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        await cluster.DeactivateAsync(Root);
        var saved = await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, saved with { TreePathsStillToIndex = new SpaceGrainState().TreePathsStillToIndex, ChildPartitions = ChildPartitionsOfThePartition.None.WithTheNamespaceMovingToItsOwnGrain(Orders, ValuesPersistenceInUse.DefaultOfASpace) });
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(Root, OutcomeOfAWrite.Refused);

        await Root.GetVariables([]);

        await ClusterConditions.WaitUntil(async () => !(await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName)).ChildPartitions.NamespacesMovingToTheirOwnGrain.Any(), "the move left in progress is cancelled");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Each_grain_removes_only_its_own_rows()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        await Add(SpaceGrainTestKit.NewInteger(Order, 1));
        cluster.VariableIndex.RefuseTheNextWritesOf(_spaceId, 1);
        await Root.RemoveVariables([Order]);
        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Order, 2)], VariableConflictPolicy.Fail);

        await Add(SpaceGrainTestKit.NewFloat(Speed, 1));

        Assert.Equal([Order, Speed], cluster.VariableIndex.RowsOf(_spaceId).Select(static row => row.Path));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_namespace_on_its_own_grain_or_the_whole_space_empties_the_index()
    {
        await Root.SetNamespaces([new NewNamespace(Orders, "")]);
        await Root.MoveNamespaceToItsOwnGrain(Orders);
        await OrdersGrain.AddVariables([SpaceGrainTestKit.NewInteger(Order, 2)], VariableConflictPolicy.Fail);
        await Add(SpaceGrainTestKit.NewFloat(Speed, 1));

        await Root.RemoveNamespaces([Orders]);
        var afterTheNamespace = cluster.VariableIndex.RowsOf(_spaceId);
        await Root.RemoveEverything();

        Assert.Equal([Speed], afterTheNamespace.Select(static row => row.Path));
        Assert.Empty(cluster.VariableIndex.RowsOf(_spaceId));
    }

    async Task Add(params NewVariable[] variables) => await Root.AddVariables(variables, VariableConflictPolicy.Fail);

    static Task WakeUp(ISpaceGrain space) =>
        space.AsReference<IRemindable>().ReceiveReminder(SpaceWakeUpReminder.Name, new TickStatus(DateTime.UtcNow, TimeSpan.FromMinutes(1), DateTime.UtcNow));
}
