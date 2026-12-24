using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing;
using static SignalStore.Engine.Tests.Spaces.SpaceGrainTestKit;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class ExistenceAcrossPartitionsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath Order = Path("orders.o1");
    static readonly VariablePath Trigger = Path("home.command");
    static readonly VariablePath Result = Path("home.result");
    static readonly VariablePath Checker = Path("home.check");

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_of_the_root_runs_again_when_the_path_it_checks_appears_and_disappears_in_a_namespace_grain()
    {
        await OrdersOnTheirOwnGrain();
        await RootEffectTellingWhetherTheOrderExists();
        await WaitForTheResult(0, "the root sees that the order does not exist");

        await _spaces.AddVariables(_spaceId, [NewFloat(Order, 1)], VariableConflictPolicy.Fail);
        await WaitForTheResult(1, "the root sees the order created in the orders grain");

        await _spaces.RemoveVariables(_spaceId, [Order]);
        await WaitForTheResult(0, "the root sees the order removed from the orders grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_keeps_following_a_path_it_checks_when_its_namespace_moves_to_its_own_grain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await RootEffectTellingWhetherTheOrderExists();
        await WaitForTheResult(0, "the root sees that the order does not exist");

        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [NewFloat(Order, 1)], VariableConflictPolicy.Fail);

        await WaitForTheResult(1, "the root sees the order created after the move");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_keeps_following_a_path_it_checks_when_its_namespace_comes_back_to_the_root()
    {
        await OrdersOnTheirOwnGrain();
        await RootEffectTellingWhetherTheOrderExists();
        await WaitForTheResult(0, "the root sees that the order does not exist");

        await _spaces.BringNamespaceBackToItsParentGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [NewFloat(Order, 1)], VariableConflictPolicy.Fail);

        await WaitForTheResult(1, "the root sees the order created after the namespace came back");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_path_below_a_namespace_whose_children_run_on_their_own_grain_exists_only_while_its_child_does()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);
        await RootEffectTellingWhetherTheOrderExists();
        await WaitForTheResult(0, "the root sees that the order does not exist");

        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Order, "")]);
        await WaitForTheResult(1, "the root sees the order created on its own grain");

        await _spaces.RemoveNamespaces(_spaceId, [Order]);
        await WaitForTheResult(0, "the root sees the order removed with its grain");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_waits_for_the_first_change_does_not_run_when_the_other_grain_first_tells_whether_the_path_exists()
    {
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Trigger, 0), NewFloat(Result, -1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Checker, "home.result = home.result + 10;\nif (Platform.Exists(\"orders.o1\"))\n{\n    home.result = 1;\n}", [Trigger], [Result], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);

        await _spaces.WriteValues(_spaceId, [new ValueWrite(Trigger, new FloatValue(1), MeasuredNow.Instance)]);

        await WaitForTheResult(9, "the effect runs only for the written trigger");
        await _spaces.AddVariables(_spaceId, [NewFloat(Order, 1)], VariableConflictPolicy.Fail);
        await WaitForTheResult(1, "the effect runs when the order appears");
        Assert.Equal(2, await RunCountOfTheChecker());
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_that_waits_for_the_first_change_sees_a_path_of_another_grain_created_as_soon_as_it_was_added()
    {
        await OrdersOnTheirOwnGrain();
        await _spaces.AddVariables(_spaceId, [NewFloat(Trigger, 0), NewFloat(Result, -1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Checker, "home.result = Platform.Exists(\"orders.o1\") ? 1 : 0;", [Trigger], [Result], start: EffectStartAtTheFirstChange.Instance)], VariableConflictPolicy.Fail);

        await _spaces.AddVariables(_spaceId, [NewFloat(Order, 1)], VariableConflictPolicy.Fail);

        await WaitForTheResult(1, "the effect runs because the order appeared after it");
    }

    async Task<int> RunCountOfTheChecker() =>
        Assert.IsType<EffectRunHistory>(Assert.IsType<EffectRunsValue>(Assert.Single(await _spaces.GetVariables(_spaceId, [Checker])).Value.Value).Runs.Value).RunCount;

    async Task RootEffectTellingWhetherTheOrderExists()
    {
        await _spaces.AddVariables(_spaceId, [NewFloat(Trigger, 0), NewFloat(Result, -1)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [NewEffect(Checker, "home.result = Platform.Exists(\"orders.o1\") ? 1 : 0;", [Trigger], [Result])], VariableConflictPolicy.Fail);
    }

    async Task OrdersOnTheirOwnGrain()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
    }

    Task WaitForTheResult(double expected, string whatIsAwaited) =>
        ClusterConditions.WaitUntil(async () => Assert.Single(await _spaces.GetVariables(_spaceId, [Result])).Value.Equals((VariableValue)new FloatValue(expected)), whatIsAwaited);

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
