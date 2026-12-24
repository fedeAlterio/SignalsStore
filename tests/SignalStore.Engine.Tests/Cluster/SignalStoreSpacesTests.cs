using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class SignalStoreSpacesTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_batch_over_two_partitions_reaches_each_owner_and_keeps_the_request_order()
    {
        await SpaceWithTheOrdersOnTheirOwnGrain();

        var added = await _spaces.AddVariables(_spaceId, [Integer("orders.o1", 1), Integer("home.pieces", 2), Integer("orders.o2", 3)], VariableConflictPolicy.Fail);
        var written = await _spaces.WriteValues(_spaceId, [Write("home.pieces", 20), Write("orders.o2", 30), Write("orders.manca", 1)]);
        var read = await _spaces.GetVariables(_spaceId, [Path("orders.o2"), Path("home.pieces"), Path("orders.o1")]);

        Assert.Equal(["orders.o1", "home.pieces", "orders.o2"], added.Added.Select(static path => path.Text));
        Assert.IsType<Written>(written.OutcomesInWriteOrder[0].Value);
        Assert.IsType<Written>(written.OutcomesInWriteOrder[1].Value);
        Assert.IsType<RejectedAsTheVariableIsMissing>(written.OutcomesInWriteOrder[2].Value);
        Assert.Equal(["orders.o2", "home.pieces", "orders.o1"], read.Select(static variable => variable.Path.Text));
        Assert.Equal(new IntegerValue(30), read[0].Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_and_resetting_reach_every_owner()
    {
        await SpaceWithTheOrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [Integer("orders.o1", 1), Integer("home.pieces", 2)], VariableConflictPolicy.Fail);
        await _spaces.WriteValues(_spaceId, [Write("home.pieces", 20), Write("orders.o1", 10)]);

        await _spaces.ResetVariables(_spaceId, [Path("orders.o1"), Path("home.pieces")]);
        var afterTheReset = await _spaces.GetVariables(_spaceId, [Path("orders.o1"), Path("home.pieces")]);
        await _spaces.RemoveVariables(_spaceId, [Path("orders.o1"), Path("home.pieces")]);

        Assert.Equal([new IntegerValue(1), new IntegerValue(2)], afterTheReset.Select(static variable => variable.Value));
        Assert.Empty(await _spaces.GetVariables(_spaceId, [Path("orders.o1"), Path("home.pieces")]));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_tree_shows_a_namespace_on_its_own_grain_and_its_content()
    {
        await SpaceWithTheOrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [Integer("orders.o1.pieces", 1)], VariableConflictPolicy.Fail);

        var rootChildren = await _spaces.GetTreeChildren(_spaceId, TheSpaceRoot.Instance);
        var orderChildren = await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders));

        Assert.Equal(Orders, Assert.IsType<NamespaceInTheTree>(Assert.Single(rootChildren).Value).Definition.Path);
        Assert.Equal(Path("orders.o1"), Assert.IsType<NamespaceInTheTree>(Assert.Single(orderChildren).Value).Definition.Path);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_over_two_partitions_starts_with_every_value_and_follows_each_owner()
    {
        await SpaceWithTheOrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [Integer("orders.o1", 1), Integer("home.pieces", 2)], VariableConflictPolicy.Fail);
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var frames = _spaces.StreamValues(_spaceId, [Path("orders.o1"), Path("home.pieces")], lifetime.Token).GetAsyncEnumerator(lifetime.Token);

        Assert.True(await frames.MoveNextAsync());
        var first = Assert.IsType<FullValueStreamFrame>(frames.Current.Value);
        await _spaces.WriteValues(_spaceId, [Write("orders.o1", 10)]);
        Assert.True(await frames.MoveNextAsync());
        var change = Assert.IsType<ChangedValuesFrame>(frames.Current.Value);
        await _spaces.WriteValues(_spaceId, [Write("home.pieces", 20)]);
        Assert.True(await frames.MoveNextAsync());
        var secondChange = Assert.IsType<ChangedValuesFrame>(frames.Current.Value);

        Assert.Equal(["home.pieces", "orders.o1"], first.Variables.Select(static variable => variable.Path.Text).Order(StringComparer.Ordinal));
        Assert.Equal(new IntegerValue(10), Assert.Single(change.Changed).Value);
        Assert.Equal(new IntegerValue(20), Assert.Single(secondChange.Changed).Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_value_stream_opened_on_a_stale_route_refreshes_the_route_for_the_next_one()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.AddVariables(_spaceId, [Integer("home.pieces", 2)], VariableConflictPolicy.Fail);
        await cluster.Client.GetGrain<ISpaceGrain>(_spaceId).MoveNamespaceToItsOwnGrain(Orders);
        await cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, Orders)).AddVariables([Integer("orders.o1", 1)], VariableConflictPolicy.Fail);
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);

        await Assert.ThrowsAsync<PathOwnedByAnotherPartitionException>(async () =>
        {
            await using var staleFrames = _spaces.StreamValues(_spaceId, [Path("orders.o1")], lifetime.Token).GetAsyncEnumerator(lifetime.Token);
            await staleFrames.MoveNextAsync();
        });
        await using var frames = _spaces.StreamValues(_spaceId, [Path("orders.o1")], lifetime.Token).GetAsyncEnumerator(lifetime.Token);

        Assert.True(await frames.MoveNextAsync());
        Assert.IsType<FullValueStreamFrame>(frames.Current.Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_stream_that_opens_again_ignores_what_the_caller_did_to_its_list()
    {
        await _spaces.AddVariables(_spaceId, [Integer("kitchen.lamps", 1), Integer("kitchen.chairs", 2)], VariableConflictPolicy.Fail);
        using var lifetime = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        List<VariablePath> paths = [Path("kitchen.lamps")];
        await using var frames = _spaces.StreamValues(_spaceId, paths, lifetime.Token).GetAsyncEnumerator(lifetime.Token);
        Assert.True(await frames.MoveNextAsync());

        paths[0] = Path("kitchen.chairs");
        await cluster.DeactivateAsync(cluster.Client.GetGrain<ISpaceGrain>(_spaceId));
        Assert.True(await frames.MoveNextAsync());

        var afterTheInterruption = Assert.IsType<ChangedValuesFrame>(frames.Current.Value);
        Assert.Equal(Path("kitchen.lamps"), Assert.Single(afterTheInterruption.Changed).Path);
        Assert.Empty(afterTheInterruption.Removed);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_request_about_nothing_calls_no_grain()
    {
        var callsToTheOwners = 0;

        var results = await new SpacePartitionDirectory(cluster.Client).CallTheOwnersOf(_spaceId, Array.Empty<VariablePath>(), static path => path, (_, _) => ValueTask.FromResult(++callsToTheOwners));

        Assert.Empty(results);
        Assert.Equal(0, callsToTheOwners);
    }

    async Task SpaceWithTheOrdersOnTheirOwnGrain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
    }

    static NewVariable Integer(string path, int startValue) => SpaceGrainTestKit.NewInteger(Path(path), startValue);

    static ValueWrite Write(string path, int value) => new(Path(path), new IntegerValue(value), MeasuredNow.Instance);

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
