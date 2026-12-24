using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;
using static SignalStore.Engine.Tests.Functions.FunctionTestKit;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class FunctionsAcrossPartitionsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath Quantity = Path("orders.quantita");
    static readonly VariablePath Doubled = Path("orders.twice");
    static readonly VariablePath Archive = Path("orders.archivio");
    static readonly SpaceFunctionDefinition TimesTwo = NewScalarFunction("twice", "value * 2", Required("value", FloatValueType));
    static readonly SpaceFunctionDefinition TimesThree = NewScalarFunction("twice", "value * 3", Required("value", FloatValueType));

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    ISpaceGrain Root => _spaces.SpaceRoot(_spaceId);

    ISpaceNamespaceGrain OrdersGrain => cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, Orders));

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_function_change_reaches_a_namespace_on_its_own_grain()
    {
        await SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain();

        await Root.SetFunction(TimesThree);

        Assert.Equal(new FloatValue(9), await ValueOf(Doubled));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_on_its_own_grain_uses_the_compiled_functions_stored_for_the_space()
    {
        await SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain();

        SpacePartitionIdentity orders = new TheNamespacePartition(_spaceId, Orders);

        Assert.Single(cluster.PackageStore.FunctionCatalogPackagesOf(_spaceId));
        Assert.Empty(cluster.PackageStore.FunctionCatalogPackagesOf(orders.ScriptPackageSpaceKey));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Only_the_root_deletes_the_compiled_functions_the_space_no_longer_uses()
    {
        await SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain();
        await Root.SetFunction(TimesThree);
        await cluster.DeactivateAsync(OrdersGrain);
        await ValueOf(Doubled);
        var packagesAfterTheNamespaceGrainStartedAgain = cluster.PackageStore.FunctionCatalogPackagesOf(_spaceId).Count;

        await cluster.DeactivateAsync(Root);
        await Root.GetTheFunctionsAtTheirVersion();

        Assert.Equal(2, packagesAfterTheNamespaceGrainStartedAgain);
        await ClusterConditions.WaitUntil(() => ValueTask.FromResult(cluster.PackageStore.FunctionCatalogPackagesOf(_spaceId).Count == 1), "the root deletes the compiled functions no longer used");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_moved_after_a_function_change_uses_the_latest_functions()
    {
        await Root.SetFunction(TimesTwo);
        await Root.SetFunction(TimesThree);

        await SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain();

        Assert.Equal(new FloatValue(9), await ValueOf(Doubled));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_grain_activated_later_reads_the_latest_functions_of_the_root()
    {
        await SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain();
        var savedRoot = await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName);
        await cluster.DeactivateAsync(OrdersGrain);
        await cluster.DeactivateAsync(Root);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, savedRoot with
        {
            Functions = new SpaceFunctionsAtAVersion(savedRoot.Functions.Version.Next(), savedRoot.Functions.FunctionsByName.SetItem(TimesThree.Name, TimesThree))
        });

        await _spaces.WriteValues(_spaceId, [new ValueWrite(Quantity, new FloatValue(4), MeasuredNow.Instance)]);

        Assert.Equal(new FloatValue(12), await ValueOf(Doubled));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_grain_that_reads_newer_functions_at_activation_keeps_its_namespaces()
    {
        await Root.SetFunction(TimesTwo);
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "Orders aperti")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Archive, "Archivio")]);
        var savedRoot = await cluster.ReadTheSavedStateOf<SpaceGrainState>(Root, SpacePartitionGrain.StateName);
        await cluster.DeactivateAsync(OrdersGrain);
        await cluster.DeactivateAsync(Root);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, savedRoot with
        {
            Functions = new SpaceFunctionsAtAVersion(savedRoot.Functions.Version.Next(), savedRoot.Functions.FunctionsByName.SetItem(TimesThree.Name, TimesThree))
        });

        var children = await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders));
        await ClusterConditions.WaitUntil(async () => (await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName)).Functions.FunctionsByName[TimesThree.Name].Equals(TimesThree), "the namespace grain adopts the newer functions");
        var childrenAfterTheFunctionsArrived = await _spaces.GetTreeChildren(_spaceId, new TheNamespaceAt(Orders));
        var savedOrders = await cluster.ReadTheSavedStateOf<SpaceGrainState>(OrdersGrain, SpacePartitionGrain.StateName);

        Assert.Equal("Archivio", Assert.IsType<NamespaceInTheTree>(Assert.Single(children).Value).Definition.Description);
        Assert.Equal("Archivio", Assert.IsType<NamespaceInTheTree>(Assert.Single(childrenAfterTheFunctionsArrived).Value).Definition.Description);
        Assert.Equal("Orders aperti", savedOrders.NamespacesByPath[Orders].Description);
        Assert.True(savedOrders.NamespacesByPath.ContainsKey(Archive));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_function_change_that_breaks_a_namespace_grain_is_rejected_everywhere()
    {
        await SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain();

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await Root.RemoveFunction(TimesTwo.Name));
        await _spaces.WriteValues(_spaceId, [new ValueWrite(Quantity, new FloatValue(4), MeasuredNow.Instance)]);

        Assert.Contains("orders.twice", rejection.Message);
        Assert.Single(await Root.GetFunctions());
        Assert.Equal(new FloatValue(8), await ValueOf(Doubled));
    }

    async Task SpaceWhoseOrdersUseTheFunctionOnTheirOwnGrain()
    {
        if ((await Root.GetFunctions()).Count == 0)
        {
            await Root.SetFunction(TimesTwo);
        }

        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Quantity, 3)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloatComputed(Doubled, "Functions.twice(orders.quantita)", Quantity)], VariableConflictPolicy.Fail);
    }

    async Task<VariableValue> ValueOf(VariablePath path) =>
        Assert.Single(await _spaces.GetVariables(_spaceId, [path])).Value;

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
