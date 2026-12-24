using System.Collections.Immutable;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Partitions;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Tree;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Storage;

namespace SignalStore.Engine.Spaces;

public sealed class SpaceNamespaceGrain : SpacePartitionGrain, ISpaceNamespaceGrain, IIncomingGrainCallFilter
{
    readonly Lazy<TheNamespacePartition> _namespacePartition;

    public SpaceNamespaceGrain(
        [PersistentState(StateName, SignalStoreGrainStorage.Name)] IPersistentState<SpaceGrainState> savedSpace,
        TimeProvider timeProvider,
        SpaceScriptCompilersAndPackages scripts,
        SpacePartitionTopology topology,
        IVariableIndexStore variableIndex,
        IOptions<EffectCreationLimitsOptions> effectCreationLimits,
        ILogger<SpaceNamespaceGrain> logger)
        : base(savedSpace, timeProvider, scripts, topology, variableIndex, effectCreationLimits, logger)
    {
        _namespacePartition = new Lazy<TheNamespacePartition>(() => SpacePartitionIdentityHelpers.ParseNamespaceGrainKey(this.GetPrimaryKeyString()));
    }

    public async ValueTask EstablishAsTheGrainOfItsNamespace(IReadOnlyList<NamespaceDefinition> namespaceAndItsAncestors, SpaceFunctionsAtAVersion functions, ValuesPersistenceAtAVersion persistence)
    {
        if (!IsEstablished)
        {
            await AdoptTheNamespacesDefinedByTheParent(namespaceAndItsAncestors);
        }

        await AdoptTheFunctionsIfTheyAreNewer(functions);
        await AdoptTheValuesPersistenceIfItIsNewer(persistence);
    }

    public ValueTask<bool> IsEstablishedByItsParent() => ValueTask.FromResult(IsEstablished);

    public ValueTask ReleaseFromItsParent() =>
        WhenEstablished(() => ForgetEverythingAfterCheckingThatThePartitionHoldsNothingBelow(NamespacePath));

    public ValueTask RejectRemovalByAnEffectIfItHoldsAnElementOfTheEditor() =>
        WhenEstablished(() => RejectRemovingByAnEffectWhatHoldsAnElementOfTheEditor(NamespacePath));

    public ValueTask RejectRemovalWhileAnotherGrainReadsItsVariables() =>
        WhenEstablished(() => RejectRemovingWhatAnotherPartitionReadsHereOrInAChildPartition([NamespacePath]));

    public ValueTask RemoveEverythingAndReleaseFromItsParent() =>
        WhenEstablished(RemoveEverythingIncludingEveryChildPartition);

    public ValueTask<IReadOnlyList<VariablePath>> FindTheElementsAFunctionChangeStopsOrReject(FunctionName changedFunction, ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName) =>
        IsEstablished
            ? FindTheElementsAFunctionChangeStopsHereOrInAChildPartitionOrReject(changedFunction, functionsByName)
            : ValueTask.FromResult<IReadOnlyList<VariablePath>>([]);

    public ValueTask AdoptTheFunctionsOfTheSpace(SpaceFunctionsAtAVersion functions) =>
        WhenEstablished(async () =>
        {
            await AdoptTheFunctionsIfTheyAreNewer(functions);
            await TellTheChildPartitionsBehindTheFunctions();
        });

    public ValueTask AdoptTheValuesPersistenceGivenByTheParent(ValuesPersistenceAtAVersion persistence) =>
        WhenEstablished(async () =>
        {
            await AdoptTheValuesPersistenceIfItIsNewer(persistence);
            await TellTheChildPartitionsBehindTheValuesPersistence();
        });

    public Task Invoke(IIncomingGrainCallContext context) =>
        IsEstablished || !context.RequiresAnEstablishedNamespace()
            ? context.Invoke()
            : throw new NamespaceNotOnItsOwnGrainException(NamespacePath);

    protected override ValueTask AdoptTheLatestFunctionsOfTheSpace() =>
        WhenEstablished(async () => await AdoptTheFunctionsIfTheyAreNewer(await GrainFactory.GetGrain<ISpaceGrain>(_namespacePartition.Value.SpaceId).GetTheFunctionsAtTheirVersion()));

    protected override SpacePartitionIdentity IdentifyThisPartition() => _namespacePartition.Value;

    protected override bool HoldsItsNamespace => IsEstablished;

    bool IsEstablished => SavedState.NamespacesByPath.ContainsKey(NamespacePath);

    VariablePath NamespacePath => _namespacePartition.Value.Path;

    async ValueTask WhenEstablished(Func<ValueTask> operation)
    {
        if (IsEstablished)
        {
            await operation();
        }
    }
}
