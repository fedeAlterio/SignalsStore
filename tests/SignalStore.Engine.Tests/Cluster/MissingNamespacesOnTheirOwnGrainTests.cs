using SignalStore.Contracts.Namespaces;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class MissingNamespacesOnTheirOwnGrainTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath FirstOrder = Path("orders.first");
    static readonly VariablePath SecondOrder = Path("orders.second");
    static readonly VariablePath FirstQuantity = Path("orders.first.quantity");
    static readonly VariablePath SecondQuantity = Path("orders.second.quantity");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_variables_creates_the_missing_namespaces_each_on_its_own_grain()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();

        await _spaces.AddVariables(_spaceId, [Quantity(FirstQuantity, 1), Quantity(SecondQuantity, 2)], VariableConflictPolicy.Fail);

        Assert.True(await IsOnItsOwnGrain(FirstOrder));
        Assert.True(await IsOnItsOwnGrain(SecondOrder));
        Assert.Equal([new FloatValue(1), new FloatValue(2)], (await _spaces.GetVariables(_spaceId, [FirstQuantity, SecondQuantity])).Select(static variable => variable.Value));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_variables_creates_the_missing_namespaces_also_when_the_routing_is_stale()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.GetVariables(_spaceId, [FirstQuantity]);
        await new SignalStoreSpaces(cluster.Client, new SpacePartitionDirectory(cluster.Client)).LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);

        await _spaces.AddVariables(_spaceId, [Quantity(FirstQuantity, 1)], VariableConflictPolicy.Fail);

        Assert.True(await IsOnItsOwnGrain(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Adding_variables_keeps_the_description_of_a_namespace_that_exists()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(FirstOrder, "The first")]);

        await _spaces.AddVariables(_spaceId, [Quantity(FirstQuantity, 1)], VariableConflictPolicy.Fail);

        Assert.Equal("The first", Assert.IsType<NamespaceInTheTree>(Assert.Single(await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders))).Value).Definition.Description);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task What_is_below_a_missing_namespace_is_missing_like_everywhere_else()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        await _spaces.AddVariables(_spaceId, [Quantity(SecondQuantity, 2)], VariableConflictPolicy.Fail);

        var written = await _spaces.WriteValues(_spaceId, [Write(FirstQuantity, 5), Write(SecondQuantity, 6)]);
        var read = await _spaces.GetVariables(_spaceId, [FirstQuantity, SecondQuantity]);

        Assert.IsType<RejectedAsTheVariableIsMissing>(written.OutcomesInWriteOrder[0].Value);
        Assert.IsType<Written>(written.OutcomesInWriteOrder[1].Value);
        Assert.Equal(new FloatValue(6), Assert.Single(read).Value);
        Assert.Contains("'orders.first'", (await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.ResetVariables(_spaceId, [FirstQuantity]))).Message);
        Assert.Contains("'orders.first'", (await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(FirstOrder)))).Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_check_never_creates_a_missing_namespace_and_says_what_to_do()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await _spaces.CheckVariablesWithoutAddingThem(_spaceId, [Quantity(FirstQuantity, 1)], VariableConflictPolicy.Fail));

        Assert.Contains("'orders.first'", rejection.Message);
        Assert.Empty(await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_set_below_a_missing_one_creates_both()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();

        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Path("orders.first.rows"), "Rows")]);

        Assert.True(await IsOnItsOwnGrain(FirstOrder));
        Assert.Equal("Rows", Assert.IsType<NamespaceInTheTree>(Assert.Single(await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(FirstOrder))).Value).Definition.Description);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_ensuring_a_variable_creates_its_missing_namespace()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        await _spaces.AddVariables(_spaceId, [Quantity(Path("home.trigger"), 0), Quantity(Path("home.done"), 0)], VariableConflictPolicy.Fail);

        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewEffect(Path("home.creator"), """
            await Platform.EnsureVariableAsync("orders.first.quantity", new VariableCreationSettings { InitialValue = VariableValue.Float(5) });
            home.done = 1;
            """, [Path("home.trigger")], [Path("home.done")])], VariableConflictPolicy.Fail);
        await ClusterConditions.WaitUntil(async () => (await _spaces.GetVariables(_spaceId, [FirstQuantity])) is [{ Value: var value }] && value.Equals((VariableValue)new FloatValue(5)), "the quantity made by the effect");

        Assert.True(await IsOnItsOwnGrain(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_tree_tells_which_namespaces_run_on_their_own_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, ""), new NewNamespace(Path("home"), "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);

        var moved = await NamespacesOfTheRootOnTheirOwnGrain();
        await _spaces.BringNamespaceBackToItsParentGrain(_spaceId, Orders);

        Assert.Equal([Orders], moved);
        Assert.Empty(await NamespacesOfTheRootOnTheirOwnGrain());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Who_follows_the_tree_is_told_when_a_namespace_moves_to_its_own_grain_and_back()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        using var stopFollowing = new CancellationTokenSource(TestTimeouts.StreamLifetime);
        await using var frames = _spaces.StreamTreeChildren(_spaceId, TheSpaceRoot.Instance, stopFollowing.Token).GetAsyncEnumerator(stopFollowing.Token);
        await FollowUntilTheOrdersAreOnTheirOwnGrain(frames, GrainOfANamespace.OfTheNamespaceAbove);

        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await FollowUntilTheOrdersAreOnTheirOwnGrain(frames, GrainOfANamespace.ItsOwn);

        await _spaces.BringNamespaceBackToItsParentGrain(_spaceId, Orders);
        await FollowUntilTheOrdersAreOnTheirOwnGrain(frames, GrainOfANamespace.OfTheNamespaceAbove);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_computed_that_reads_a_missing_namespace_is_rejected_by_the_grain_that_would_hold_it()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        var total = SpaceGrainTestKit.NewFloatComputed(Path("total"), "orders.first.quantity * 2", FirstQuantity);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.AddVariables(_spaceId, [total], VariableConflictPolicy.Fail));
    }

    [Theory(Timeout = TestTimeouts.Test)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_grain_that_failed_to_start_is_started_by_the_next_call(bool setsTheNamespaceAgain)
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        cluster.PartitionRegistry.FailTheNextRegistrationIn(_spaceId);
        await Assert.ThrowsAnyAsync<Exception>(async () => await _spaces.SetNamespaces(_spaceId, [new NewNamespace(FirstOrder, "")]));

        await (setsTheNamespaceAgain
            ? _spaces.SetNamespaces(_spaceId, [new NewNamespace(FirstOrder, "")])
            : DiscardTheResult(_spaces.AddVariables(_spaceId, [Quantity(FirstQuantity, 1)], VariableConflictPolicy.Fail)));

        Assert.True(await IsOnItsOwnGrain(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_the_namespace_above_removes_every_grain_below_and_lets_them_be_created_again()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        await _spaces.AddVariables(_spaceId, [Quantity(FirstQuantity, 1), Quantity(SecondQuantity, 2)], VariableConflictPolicy.Fail);

        await _spaces.RemoveNamespaces(_spaceId, [Orders]);
        Assert.Empty(await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
        await SpaceWhoseOrdersRunEachOnItsOwnGrain();
        await _spaces.AddVariables(_spaceId, [Quantity(FirstQuantity, 3)], VariableConflictPolicy.Fail);

        Assert.Equal(new FloatValue(3), Assert.Single(await _spaces.GetVariables(_spaceId, [FirstQuantity])).Value);
    }

    static async ValueTask DiscardTheResult<TResult>(ValueTask<TResult> call) => await call;

    static async Task FollowUntilTheOrdersAreOnTheirOwnGrain(IAsyncEnumerator<TreeChildrenFrame> frames, GrainOfANamespace grain)
    {
        while (await frames.MoveNextAsync())
        {
            if (Assert.IsType<NamespaceInTheTree>(Assert.Single(frames.Current.Children).Value).Grain == grain)
            {
                return;
            }
        }

        Assert.Fail("The stream ended first.");
    }

    async Task SpaceWhoseOrdersRunEachOnItsOwnGrain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);
    }

    async Task<IReadOnlyList<VariablePath>> NamespacesOfTheRootOnTheirOwnGrain() =>
        [.. (await _spaces.GetTreeChildren(_spaceId, TheSpaceRoot.Instance)).Select(static child => Assert.IsType<NamespaceInTheTree>(child.Value)).Where(static child => child.Grain is not GrainOfANamespace.OfTheNamespaceAbove).Select(static child => child.Definition.Path)];

    async Task<bool> IsOnItsOwnGrain(VariablePath namespacePath) =>
        await cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, namespacePath)).IsEstablishedByItsParent()
        && (await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None)).Contains(namespacePath);

    static NewVariable Quantity(VariablePath path, double value) => SpaceGrainTestKit.NewFloat(path, value);

    static ValueWrite Write(VariablePath path, double value) => new(path, new FloatValue(value), MeasuredNow.Instance);

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
