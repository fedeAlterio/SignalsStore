using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Routing;
using SignalStore.Engine.Tests.Spaces;

namespace SignalStore.Engine.Tests.Cluster;

[Collection(SignalStoreClusterCollection.Name)]
public sealed class ValuesPersistenceAcrossPartitionsTests(SignalStoreTestCluster cluster)
{
    static readonly VariablePath Orders = Path("orders");
    static readonly VariablePath FirstOrder = Path("orders.o1");
    static readonly VariablePath Pieces = Path("orders.o1.pieces");
    static readonly ValuesPersistencePolicy EveryHour = PersistValuesEveryInterval.Create(TimeSpan.FromHours(1));

    readonly Guid _spaceId = Guid.NewGuid();
    readonly SignalStoreSpaces _spaces = new(cluster.Client, new SpacePartitionDirectory(cluster.Client));

    ISpaceGrain Root => _spaces.SpaceRoot(_spaceId);

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_policy_of_the_space_reaches_every_grain_that_chose_none()
    {
        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();

        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, EveryHour);

        var chosenByTheSpace = new ValuesPersistenceInUse(EveryHour, TheSpaceRoot.Instance);
        Assert.Equal(chosenByTheSpace, await PersistenceOf(Orders));
        Assert.Equal(chosenByTheSpace, await PersistenceOf(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task The_choice_of_a_namespace_wins_over_the_space_and_is_inherited_below()
    {
        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();

        await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, new ChosenValuesPersistence(PersistValuesOnEveryChange.Instance));
        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, EveryHour);

        var chosenByTheOrders = new ValuesPersistenceInUse(PersistValuesOnEveryChange.Instance, new TheNamespaceAt(Orders));
        Assert.Equal(chosenByTheOrders, await PersistenceOf(Orders));
        Assert.Equal(chosenByTheOrders, await PersistenceOf(FirstOrder));
        Assert.Equal(new ValuesPersistenceInUse(EveryHour, TheSpaceRoot.Instance), await _spaces.GetValuesPersistenceOf(_spaceId, TheSpaceRoot.Instance));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_that_inherits_again_uses_the_policy_of_its_parent()
    {
        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();
        await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, new ChosenValuesPersistence(PersistValuesOnEveryChange.Instance));
        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, EveryHour);

        await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, InheritedValuesPersistence.Instance);

        Assert.Equal(new ValuesPersistenceInUse(EveryHour, TheSpaceRoot.Instance), await PersistenceOf(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_moved_to_its_own_grain_starts_with_the_policy_of_its_parent()
    {
        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, EveryHour);

        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();

        Assert.Equal(new ValuesPersistenceInUse(EveryHour, TheSpaceRoot.Instance), await PersistenceOf(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_namespace_on_the_grain_of_its_parent_cannot_choose()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);

        var rejection = await Assert.ThrowsAsync<SignalStoreValidationException>(async () =>
            await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, new ChosenValuesPersistence(EveryHour)));

        Assert.Contains("move it to its own grain", rejection.Message);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_empty_choice_is_rejected()
    {
        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();

        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, default));
        await Assert.ThrowsAsync<SignalStoreValidationException>(async () => await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, new ChosenValuesPersistence(default)));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task Each_grain_saves_its_values_when_its_own_policy_says()
    {
        var piecesOfTheLine = Path("home.pieces");
        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();
        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, EveryHour);
        await _spaces.SetValuesPersistenceOfTheNamespace(_spaceId, Orders, new ChosenValuesPersistence(PersistValuesOnEveryChange.Instance));
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewInteger(Pieces, 1), SpaceGrainTestKit.NewInteger(piecesOfTheLine, 1)], VariableConflictPolicy.Fail);

        await _spaces.WriteValues(_spaceId, [Write(Pieces, 2), Write(piecesOfTheLine, 2)]);

        Assert.Equal(new IntegerValue(2), (await SavedStateOf(GrainOf(FirstOrder))).VariablesByPath[Pieces].Value);
        Assert.Equal(new IntegerValue(1), (await SavedStateOf(Root)).VariablesByPath[piecesOfTheLine].Value);
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_child_behind_the_policy_receives_it_when_its_parent_activates()
    {
        await SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains();
        var savedRoot = await SavedStateOf(Root);
        await cluster.DeactivateAsync(Root);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, savedRoot with
        {
            ChildPartitions = savedRoot.ChildPartitions.WithThePersistenceOfTheChildPartition(Orders, new ValuesPersistenceInUse(EveryHour, new TheNamespaceAt(Orders)))
        });

        await Root.GetFunctions();

        await ClusterConditions.WaitUntil(async () => (await PersistenceOf(FirstOrder)).Policy.Equals(EveryHour), "the grain below adopts the policy its parent could not deliver");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task An_effect_chooses_the_policy_of_the_namespace_it_creates()
    {
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);

        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewFloat(Path("home.command"), 1), SpaceGrainTestKit.NewFloat(Path("home.result"), 0)], VariableConflictPolicy.Fail);
        await _spaces.AddVariables(_spaceId, [SpaceGrainTestKit.NewEffect(Path("home.creator"), """
            await Platform.EnsureNamespaceAsync("orders.o1", new NamespaceCreationSettings { ValuesPersistence = ValuesPersistence.EveryInterval(TimeSpan.FromHours(1)) });
            home.result = home.command;
            """, [Path("home.command")], [Path("home.result")])], VariableConflictPolicy.Fail);

        await ClusterConditions.WaitUntil(async () => await GrainOf(FirstOrder).IsEstablishedByItsParent(), "the effect creates the namespace");
        Assert.Equal(new ValuesPersistenceInUse(EveryHour, new TheNamespaceAt(FirstOrder)), await PersistenceOf(FirstOrder));
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_move_interrupted_halfway_keeps_the_policy_chosen_for_the_namespace()
    {
        var chosen = new ValuesPersistenceInUse(EveryHour, new TheNamespaceAt(FirstOrder));
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        await _spaces.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(_spaceId, Orders);
        var savedRoot = await SavedStateOf(Root);
        await cluster.DeactivateAsync(Root);
        await cluster.SeedTheSavedStateOf(Root, SpacePartitionGrain.StateName, savedRoot with
        {
            NamespacesByPath = savedRoot.NamespacesByPath.Add(FirstOrder, NamespaceDefinition.Create(FirstOrder, "", CreatedByTheEditor.Instance)),
            ChildPartitions = savedRoot.ChildPartitions.WithTheNamespaceMovingToItsOwnGrain(FirstOrder, chosen)
        });

        await Root.GetFunctions();

        await ClusterConditions.WaitUntil(async () => await GrainOf(FirstOrder).IsEstablishedByItsParent(), "the move completes");
        await ClusterConditions.WaitUntil(async () => (await PersistenceOf(FirstOrder)).Equals(chosen), "the namespace uses the policy chosen for it");
    }

    [Fact(Timeout = TestTimeouts.Test)]
    public async Task A_move_that_failed_before_the_policy_was_adopted_delivers_it_when_the_move_is_asked_again()
    {
        await _spaces.SetValuesPersistenceOfTheSpace(_spaceId, PersistValuesOnEveryChange.Instance);
        await _spaces.SetNamespaces(_spaceId, [new NewNamespace(Orders, "")]);
        GrainStorageWithFailuresChosenByTheTest.ChooseTheOutcomesOfTheNextWritesOf(GrainOf(Orders), OutcomeOfAWrite.Saved, OutcomeOfAWrite.Refused);
        await Assert.ThrowsAnyAsync<Exception>(async () => await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders));

        await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, Orders);

        Assert.Equal(1, GrainStorageWithFailuresChosenByTheTest.NumberOfFailedWritesOf(GrainOf(Orders)));
        Assert.Equal(new ValuesPersistenceInUse(PersistValuesOnEveryChange.Instance, TheSpaceRoot.Instance), await PersistenceOf(Orders));
    }

    async Task SpaceWithTheOrdersAndTheFirstOrderOnTheirOwnGrains()
    {
        foreach (var path in new[] { Orders, FirstOrder })
        {
            await _spaces.SetNamespaces(_spaceId, [new NewNamespace(path, "")]);
            await _spaces.MoveNamespaceToItsOwnGrain(_spaceId, path);
        }
    }

    ValueTask<ValuesPersistenceInUse> PersistenceOf(VariablePath namespacePath) => _spaces.GetValuesPersistenceOf(_spaceId, new TheNamespaceAt(namespacePath));

    ISpaceNamespaceGrain GrainOf(VariablePath namespacePath) => cluster.Client.GetNamespacePartition(new TheNamespacePartition(_spaceId, namespacePath));

    Task<SpaceGrainState> SavedStateOf(IAddressable grain) => cluster.ReadTheSavedStateOf<SpaceGrainState>(grain, SpacePartitionGrain.StateName);

    static ValueWrite Write(VariablePath path, int value) => new(path, new IntegerValue(value), MeasuredNow.Instance);

    static VariablePath Path(string text) => VariablePath.ParseOrThrow(text);
}
