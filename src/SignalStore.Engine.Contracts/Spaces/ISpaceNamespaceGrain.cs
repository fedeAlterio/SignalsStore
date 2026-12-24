using System.Collections.Immutable;
using Orleans.Concurrency;
using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Contracts.Spaces;

public interface ISpaceNamespaceGrain : ISpacePartition, IGrainWithStringKey
{
    ValueTask EstablishAsTheGrainOfItsNamespace(IReadOnlyList<NamespaceDefinition> namespaceAndItsAncestors, SpaceFunctionsAtAVersion functions, ValuesPersistenceAtAVersion persistence);

    ValueTask<IReadOnlyList<VariablePath>> FindTheElementsAFunctionChangeStopsOrReject(FunctionName changedFunction, ImmutableDictionary<FunctionName, SpaceFunctionDefinition> functionsByName);

    ValueTask AdoptTheFunctionsOfTheSpace(SpaceFunctionsAtAVersion functions);

    ValueTask AdoptTheValuesPersistenceGivenByTheParent(ValuesPersistenceAtAVersion persistence);

    [AlwaysInterleave]
    [ReadOnly]
    ValueTask<bool> IsEstablishedByItsParent();

    ValueTask ReleaseFromItsParent();

    [ReadOnly]
    ValueTask RejectRemovalByAnEffectIfItHoldsAnElementOfTheEditor();

    [ReadOnly]
    ValueTask RejectRemovalWhileAnotherGrainReadsItsVariables();

    ValueTask RemoveEverythingAndReleaseFromItsParent();
}
