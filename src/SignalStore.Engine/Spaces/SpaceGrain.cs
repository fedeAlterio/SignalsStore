using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Persistence.Helpers;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Tree;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Storage;

namespace SignalStore.Engine.Spaces;

public sealed class SpaceGrain(
    [PersistentState(SpacePartitionGrain.StateName, SignalStoreGrainStorage.Name)] IPersistentState<SpaceGrainState> savedSpace,
    TimeProvider timeProvider,
    SpaceScriptCompilersAndPackages scripts,
    SpacePartitionTopology topology,
    IVariableIndexStore variableIndex,
    IOptions<EffectCreationLimitsOptions> effectCreationLimits,
    ILogger<SpaceGrain> logger)
    : SpacePartitionGrain(savedSpace, timeProvider, scripts, topology, variableIndex, effectCreationLimits, logger), ISpaceGrain, IIncomingGrainCallFilter
{
    public ValueTask RemoveEverything() => RemoveEverythingIncludingEveryChildPartition();

    public async ValueTask SetValuesPersistence(ValuesPersistencePolicy policy)
    {
        await UseThePersistenceAndGiveItToTheChildPartitions(ValuesPersistence.ChangedTo(new ValuesPersistenceInUse(policy.RejectInvalidPolicy(), TheSpaceRoot.Instance)));
        await TellTheChildPartitionsBehindTheValuesPersistence();
    }

    public Task Invoke(IIncomingGrainCallContext context) =>
        SavedState.IsDeleted && context.RequiresASpaceThatIsNotDeleted()
            ? throw new SpaceDeletedException()
            : context.Invoke();

    protected override bool CanBeFilledAgainAfterItsRemoval => false;

    protected override SpacePartitionIdentity IdentifyThisPartition() => new TheRootPartition(this.GetPrimaryKey());
}
