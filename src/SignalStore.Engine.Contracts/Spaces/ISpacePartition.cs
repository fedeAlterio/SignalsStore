using Orleans.Concurrency;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Contracts.Spaces;

public interface ISpacePartition : IGrain
{
    ValueTask<AddVariablesResult> AddVariables(IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy);

    ValueTask<IReadOnlyList<VariableSnapshot>> CheckVariablesWithoutAddingThem(IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy);

    ValueTask<WriteValuesResult> WriteValues(IReadOnlyList<ValueWrite> writes);

    ValueTask<WriteValuesResult> WriteJsonValues(IReadOnlyList<JsonValueWrite> writes);

    ValueTask ChangeMetadata(IReadOnlyList<VariableMetadataChange> changes);

    ValueTask ResetVariables(IReadOnlyList<VariablePath> paths);

    ValueTask RemoveVariables(IReadOnlyList<VariablePath> paths);

    ValueTask<IReadOnlyList<VariableSnapshot>> GetVariables(IReadOnlyList<VariablePath> paths);

    ValueTask SetNamespaces(IReadOnlyList<NewNamespace> namespaces);

    ValueTask CreateTheMissingNamespaces(IReadOnlyList<VariablePath> paths);

    ValueTask RemoveNamespaces(IReadOnlyList<VariablePath> paths);

    ValueTask<IReadOnlyList<SpaceTreeChild>> GetTreeChildren(TreeParent parent);

    IAsyncEnumerable<TreeChildrenFrame> StreamTreeChildren(TreeParent parent, CancellationToken cancellationToken);

    IAsyncEnumerable<ValueStreamFrame> StreamValues(IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken);

    ValueTask MoveNamespaceToItsOwnGrain(VariablePath namespacePath);

    ValueTask BringNamespaceBackToItsParentGrain(VariablePath namespacePath);

    ValueTask LetEveryChildOfTheNamespaceRunOnItsOwnGrain(VariablePath namespacePath);

    ValueTask SetValuesPersistenceOfAChildPartition(VariablePath namespacePath, ValuesPersistenceChoice choice);

    [ReadOnly]
    ValueTask<ValuesPersistenceInUse> GetValuesPersistenceOf(TreeParent node);

    ValueTask ApplyATreeChangeOfAnEffect(TreeChangeOfAnEffect change);

    [AlwaysInterleave]
    [ReadOnly]
    ValueTask<bool> HoldsAVariableOrANamespaceAt(VariablePath path);

    [AlwaysInterleave]
    [ReadOnly]
    ValueTask<ChildPartitionRouting> GetChildPartitionRouting();

    [AlwaysInterleave]
    ValueTask<VariablesDescribedByTheirOwner> DescribeTheVariablesReadByACheck(IReadOnlyList<VariablePath> paths);

    [AlwaysInterleave]
    ValueTask<VariablesDescribedByTheirOwner> DescribeTheVariablesToReplicateFor(SpacePartitionIdentity consumer, IReadOnlyList<VariablePath> paths);

    [AlwaysInterleave]
    [ReadOnly]
    ValueTask<ExistenceDescribedByTheOwner> DescribeTheExistenceOf(IReadOnlyList<VariablePath> paths);

    [AlwaysInterleave]
    [ReadOnly]
    ValueTask<UpstreamOfThePaths> WalkUpstreamOf(IReadOnlyList<VariablePath> paths);

    ValueTask ReceiveTheMessagesOfAnotherPartition(SpacePartitionIdentity sender, MessagesBetweenPartitions messages);
}
