using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Spaces.Routing.Abstractions;

public interface ISignalStoreSpaces
{
    ISpaceGrain SpaceRoot(Guid spaceId);

    ValueTask<AddVariablesResult> AddVariables(Guid spaceId, IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy);

    ValueTask<IReadOnlyList<VariableSnapshot>> CheckVariablesWithoutAddingThem(Guid spaceId, IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy);

    ValueTask<WriteValuesResult> WriteValues(Guid spaceId, IReadOnlyList<ValueWrite> writes);

    ValueTask<WriteValuesResult> WriteJsonValues(Guid spaceId, IReadOnlyList<JsonValueWrite> writes);

    ValueTask ChangeMetadata(Guid spaceId, IReadOnlyList<VariableMetadataChange> changes);

    ValueTask ResetVariables(Guid spaceId, IReadOnlyList<VariablePath> paths);

    ValueTask RemoveVariables(Guid spaceId, IReadOnlyList<VariablePath> paths);

    ValueTask<IReadOnlyList<VariableSnapshot>> GetVariables(Guid spaceId, IReadOnlyList<VariablePath> paths);

    ValueTask SetNamespaces(Guid spaceId, IReadOnlyList<NewNamespace> namespaces);

    ValueTask RemoveNamespaces(Guid spaceId, IReadOnlyList<VariablePath> paths);

    ValueTask<IReadOnlyList<SpaceTreeChild>> GetTreeChildren(Guid spaceId, TreeParent parent);

    IAsyncEnumerable<TreeChildrenFrame> StreamTreeChildren(Guid spaceId, TreeParent parent, CancellationToken cancellationToken);

    IAsyncEnumerable<ValueStreamFrame> StreamValues(Guid spaceId, IReadOnlyList<VariablePath> paths, CancellationToken cancellationToken);

    ValueTask MoveNamespaceToItsOwnGrain(Guid spaceId, VariablePath namespacePath);

    ValueTask BringNamespaceBackToItsParentGrain(Guid spaceId, VariablePath namespacePath);

    ValueTask LetEveryChildOfTheNamespaceRunOnItsOwnGrain(Guid spaceId, VariablePath namespacePath);

    ValueTask SetValuesPersistenceOfTheSpace(Guid spaceId, ValuesPersistencePolicy policy);

    ValueTask SetValuesPersistenceOfTheNamespace(Guid spaceId, VariablePath namespacePath, ValuesPersistenceChoice choice);

    ValueTask<ValuesPersistenceInUse> GetValuesPersistenceOf(Guid spaceId, TreeParent node);
}
