using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Evaluation;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class EffectsAcrossPartitionsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath Order = Path("orders.o1");
    static readonly VariablePath Quantity = Path("orders.o1.quantita");
    static readonly VariablePath Trigger = Path("home.command");
    static readonly VariablePath Result = Path("home.result");
    static readonly VariablePath Creator = Path("home.creator");
    const string CreateOrDeleteTheOrder = """
        if (home.command == 1)
        {
            await Platform.EnsureNamespaceAsync("orders.o1");
            await Platform.EnsureVariableAsync("orders.o1.quantita", new VariableCreationSettings { InitialValue = VariableValue.Float(5) });
        }
        else if (home.command == 2)
        {
            await Platform.DeleteNamespaceAsync("orders.o1");
        }
        home.result = home.command;
        """;

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_creates_each_child_of_a_namespace_that_asks_for_it_on_its_own_grain()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain(CreateOrDeleteTheOrder);

        await RunTheCreatorWith(1);

        Assert.True(await GrainOf(Order).IsEstablishedByItsParent());
        Assert.Contains(Order, await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
        Assert.Equal(new FloatValue(5), Assert.Single(await _spaces.GetVariables(_spaceId, [Quantity])).Value);
        Assert.Equal(Order, Assert.IsType<NamespaceInTheTree>(Assert.Single(await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders))).Value).Definition.Path);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_set_in_the_editor_below_a_namespace_that_asks_for_it_runs_on_its_own_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);

        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Order, "first")]);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Quantity, 2)], VariableConflictPolicy.Fail);

        Assert.True(await GrainOf(Order).IsEstablishedByItsParent());
        Assert.Equal(new FloatValue(2), Assert.Single(await GrainOf(Order).GetVariables([Quantity])).Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_variable_cannot_be_added_directly_below_a_namespace_whose_every_child_runs_on_its_own_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Path("orders.total"), 0)], VariableConflictPolicy.Fail));

        Assert.Contains("'orders'", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Every_child_on_its_own_grain_is_refused_for_a_namespace_that_already_has_children()
    {
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Path("orders.total"), 0)], VariableConflictPolicy.Fail);

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_reads_checks_and_writes_a_variable_of_another_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Path("orders.quantita"), 3)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Trigger, 0), SpaceGrainTestKit.NewFloat(Result, 0)], VariableConflictPolicy.Fail);

        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewEffect(Creator, """
            var quantity = await Platform.ReadAsync<double>("orders.quantita");
            await Platform.WriteAsync("orders.quantita", quantity + 1);
            home.result = await Platform.ExistsAsync("orders.quantita") ? quantity : -1;
            """, [Trigger], [Result])], VariableConflictPolicy.Fail);
        await WaitForTheResult(3);

        Assert.Equal(new FloatValue(4), Assert.Single(await _spaces.GetVariables(_spaceId, [Path("orders.quantita")])).Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_deleting_a_namespace_removes_the_grain_of_its_child()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain(CreateOrDeleteTheOrder);
        await RunTheCreatorWith(1);

        await RunTheCreatorWith(2);

        Assert.False(await GrainOf(Order).IsEstablishedByItsParent());
        Assert.DoesNotContain(Order, await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
        Assert.Empty(await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_cannot_delete_a_namespace_whose_grain_holds_an_element_of_the_editor()
    {
        await SpaceWhoseOrdersRunEachOnItsOwnGrain(CreateOrDeleteTheOrder);
        await RunTheCreatorWith(1);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewString(Path("orders.o1.nota"), "a mano")], VariableConflictPolicy.Fail);

        await _spaces.WriteValues(_spaceId, [new ValueWrite(Trigger, new FloatValue(2), MeasuredNow.Instance)]);
        await ClusterConditions.WaitUntil(async () => await LastRunOfTheCreator() is { Value: EvaluationFailed }, "the deletion fails");

        Assert.Contains("orders.o1.nota", Assert.IsType<EvaluationFailed>((await LastRunOfTheCreator()).Value).Error);
        Assert.True(await GrainOf(Order).IsEstablishedByItsParent());
        Assert.Equal(2, (await GrainOf(Order).GetVariables([Quantity, Path("orders.o1.nota")])).Count);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Removing_a_namespace_in_the_editor_removes_every_grain_below_it()
    {
        var home = Path("home");
        var lineOrders = Path("home.orders");
        var firstOrder = Path("home.orders.o1");
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(lineOrders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, lineOrders);
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(firstOrder, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, firstOrder);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Path("home.orders.o1.pieces"), 1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloatComputed(Path("home.orders.o1.twice"), "home.orders.o1.pieces * 2.0", Path("home.orders.o1.pieces"))], VariableConflictPolicy.Fail);
        SpacePartitionIdentity firstOrderGrain = new TheNamespacePartition(_spaceId, firstOrder);
        Assert.NotEmpty(cluster.PackageStore.AllPackagesOf(firstOrderGrain.ScriptPackageSpaceKey));

        await _spaces.RemoveNamespaces(_spaceId, [home]);

        Assert.Empty(await cluster.PartitionRegistry.ListPartitionsOf(_spaceId, CancellationToken.None));
        Assert.Empty(await _spaces.GetTreeChildren(_spaceId, TheSpaceRoot.Instance));
        Assert.False(await GrainOf(lineOrders).IsEstablishedByItsParent());
        Assert.False(await GrainOf(firstOrder).IsEstablishedByItsParent());
        Assert.Empty(cluster.PackageStore.AllPackagesOf(firstOrderGrain.ScriptPackageSpaceKey));
    }

    async Task SpaceWhoseOrdersRunEachOnItsOwnGrain(string creatorScript)
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Trigger, 0), SpaceGrainTestKit.NewFloat(Result, 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewEffect(Creator, creatorScript, [Trigger], [Result])], VariableConflictPolicy.Fail);
        await WaitForTheResult(0);
    }

    async Task RunTheCreatorWith(double command)
    {
        await _spaces.WriteValues(_spaceId, [new ValueWrite(Trigger, new FloatValue(command), MeasuredNow.Instance)]);
        await WaitForTheResult(command);
    }

    Task WaitForTheResult(double expected) =>
        ClusterConditions.WaitUntil(async () => Assert.Single(await _spaces.GetVariables(_spaceId, [Result])).Value.Equals((VariableValue)new FloatValue(expected)), $"the result {expected}");

    async Task<EvaluationOutcome> LastRunOfTheCreator() =>
        Assert.IsType<EffectVariableSnapshot>(Assert.Single(await _spaces.GetVariables(_spaceId, [Creator])).Kind.Value).LastRun;

    ISpaceNamespaceGrain GrainOf(VariablePath namespacePath) =>
        cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, namespacePath));

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
