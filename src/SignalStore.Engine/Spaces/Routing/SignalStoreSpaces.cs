using System.Runtime.CompilerServices;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.Engine.Spaces.Routing.Helpers;
using SignalStore.Engine.Spaces.Routing.Streaming;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.Routing;

public sealed class SignalStoreSpaces(IGrainFactory grains, SpacePartitionDirectory directory) : ISignalStoreSpaces
{
    public ISpaceGrain SpaceRoot(Guid spaceId) => grains.GetGrain<ISpaceGrain>(spaceId);

    public async ValueTask<AddVariablesResult> AddVariables(Guid spaceId, IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy) =>
        (await directory.CallTheOwnersOf(spaceId, variables, static variable => variable.Path, (owner, batch) => owner.AddVariables(batch, conflictPolicy), TheNamespaceIsCreatedFirst.Instance))
        .CombinedInRequestOrder(variables);

    public async ValueTask<IReadOnlyList<VariableSnapshot>> CheckVariablesWithoutAddingThem(Guid spaceId, IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy) =>
        (await directory.CallTheOwnersOf(spaceId, variables, static variable => variable.Path, (owner, batch) => owner.CheckVariablesWithoutAddingThem(batch, conflictPolicy)))
        .CombinedInRequestOrder([.. variables.Select(static variable => variable.Path)]);

    public async ValueTask<WriteValuesResult> WriteValues(Guid spaceId, IReadOnlyList<ValueWrite> writes) =>
        (await directory.CallTheOwnersOf(spaceId, writes, static write => write.Path, static (owner, batch) => owner.WriteValues(batch), new TheMissingItemsAreAnswered<ValueWrite, WriteValuesResult>(static batch => batch.RejectedAsMissing())))
        .CombinedInRequestOrder(writes.Count);

    public async ValueTask<WriteValuesResult> WriteJsonValues(Guid spaceId, IReadOnlyList<JsonValueWrite> writes) =>
        (await directory.CallTheOwnersOf(spaceId, writes, static write => write.Path, static (owner, batch) => owner.WriteJsonValues(batch), new TheMissingItemsAreAnswered<JsonValueWrite, WriteValuesResult>(static batch => batch.RejectedAsMissing())))
        .CombinedInRequestOrder(writes.Count);

    public ValueTask ChangeMetadata(Guid spaceId, IReadOnlyList<VariableMetadataChange> changes) =>
        directory.CallTheOwnersOf(spaceId, changes, static change => change.Path, static (owner, batch) => owner.ChangeMetadata(batch));

    public ValueTask ResetVariables(Guid spaceId, IReadOnlyList<VariablePath> paths) =>
        directory.CallTheOwnersOf(spaceId, paths, static path => path, static (owner, batch) => owner.ResetVariables(batch));

    public ValueTask RemoveVariables(Guid spaceId, IReadOnlyList<VariablePath> paths) =>
        directory.CallTheOwnersOf(spaceId, paths, static path => path, static (owner, batch) => owner.RemoveVariables(batch));

    public async ValueTask<IReadOnlyList<VariableSnapshot>> GetVariables(Guid spaceId, IReadOnlyList<VariablePath> paths) =>
        (await directory.CallTheOwnersOf(spaceId, paths, static path => path, static (owner, batch) => owner.GetVariables(batch), new TheMissingItemsAreAnswered<VariablePath, IReadOnlyList<VariableSnapshot>>(static _ => [])))
        .CombinedInRequestOrder(paths);

    public ValueTask SetNamespaces(Guid spaceId, IReadOnlyList<NewNamespace> namespaces) =>
        directory.CallTheOwnersOf(spaceId, namespaces, static definition => definition.Path, static (owner, batch) => owner.SetNamespaces(batch), TheNamespaceIsCreatedFirst.Instance);

    public ValueTask RemoveNamespaces(Guid spaceId, IReadOnlyList<VariablePath> paths) =>
        directory.CallTheOwnersOf(spaceId, paths, static path => path, static (owner, batch) => owner.RemoveNamespaces(batch));

    public ValueTask<IReadOnlyList<SpaceTreeChild>> GetTreeChildren(Guid spaceId, TreeParent parent) =>
        directory.CallThePartitionOwningTheChildrenOf(spaceId, parent, partition => partition.GetTreeChildren(parent));

    public IAsyncEnumerable<TreeChildrenFrame> StreamTreeChildren(Guid spaceId, TreeParent parent, CancellationToken cancellationToken)
    {
        Func<CancellationToken, ValueTask<IAsyncEnumerable<TreeChildrenFrame>>> openTheStream = readerLeft =>
            directory.CallThePartitionOwningTheChildrenOf(spaceId, parent, partition => partition.StreamTreeChildren(parent, readerLeft).WaitForTheFirstItem(readerLeft));
        return openTheStream.ReopenedFromTheStartWheneverItsGrainStops(cancellationToken);
    }

    public async IAsyncEnumerable<ValueStreamFrame> StreamValues(Guid spaceId, IReadOnlyList<VariablePath> paths, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var streamsOfEachOwner = await StreamsOfEachOwner(spaceId, paths, cancellationToken);
        await foreach (var frame in streamsOfEachOwner.MergeTheStreamsOfEachOwner(cancellationToken))
        {
            yield return frame;
        }
    }

    public ValueTask MoveNamespaceToItsOwnGrain(Guid spaceId, VariablePath namespacePath) =>
        directory.CallThePartitionOwning(spaceId, namespacePath, owner => owner.MoveNamespaceToItsOwnGrain(namespacePath));

    public ValueTask BringNamespaceBackToItsParentGrain(Guid spaceId, VariablePath namespacePath) =>
        directory.CallThePartitionOwning(spaceId, namespacePath, owner => owner.BringNamespaceBackToItsParentGrain(namespacePath));

    public ValueTask LetEveryChildOfTheNamespaceRunOnItsOwnGrain(Guid spaceId, VariablePath namespacePath) =>
        directory.CallThePartitionOwningTheChildrenOf(spaceId, new TheNamespaceAt(namespacePath), partition => partition.LetEveryChildOfTheNamespaceRunOnItsOwnGrain(namespacePath));

    public ValueTask SetValuesPersistenceOfTheSpace(Guid spaceId, ValuesPersistencePolicy policy) => SpaceRoot(spaceId).SetValuesPersistence(policy);

    public ValueTask SetValuesPersistenceOfTheNamespace(Guid spaceId, VariablePath namespacePath, ValuesPersistenceChoice choice) =>
        directory.CallThePartitionOwning(spaceId, namespacePath, owner => owner.SetValuesPersistenceOfAChildPartition(namespacePath, choice));

    public ValueTask<ValuesPersistenceInUse> GetValuesPersistenceOf(Guid spaceId, TreeParent node) =>
        directory.CallThePartitionOwningTheChildrenOf(spaceId, node, partition => partition.GetValuesPersistenceOf(node));

    async ValueTask<IReadOnlyList<IAsyncEnumerable<ValueStreamFrame>>> StreamsOfEachOwner(Guid spaceId, IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken)
    {
        var batches = await directory.CallTheOwnersOf(spaceId, paths, static path => path, (owner, batch) => ValueTask.FromResult(StreamOfOneOwner(spaceId, owner, batch, cancellationToken)));
        return [.. batches.Select(static batch => batch.Result)];
    }

    IAsyncEnumerable<ValueStreamFrame> StreamOfOneOwner(Guid spaceId, ISpacePartition owner, IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken)
    {
        VariablePath[] pathsAtThisMoment = [.. paths];
        Func<IAsyncEnumerable<ValueStreamFrame>> openTheStream = () => owner.StreamValues(pathsAtThisMoment, cancellationToken);
        return openTheStream
            .ReopenedWithOnlyTheChangesWheneverItsGrainStops(pathsAtThisMoment, cancellationToken)
            .ForgettingTheRoutingWhenAPathMoved(() => directory.ForgetTheRoutingOf(spaceId), cancellationToken);
    }
}
