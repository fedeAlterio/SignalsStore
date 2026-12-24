using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Tree.Abstractions;
using SignalStore.Engine.Spaces.Tree.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public async ValueTask ApplyATreeChangeOfAnEffect(TreeChangeOfAnEffect change)
    {
        RejectAPathOwnedByAnotherPartition(change.ChangedPath);
        await ApplyTheTreeChangeHere(change);
    }

    ValueTask ISpaceTreeChangesOfEffects.EnsureNamespace(VariablePath path, string description, ValuesPersistenceChoice persistence, CreatedByAnEffect provenance) =>
        ApplyTheTreeChangeAfterCreatingTheNamespacesItLacks(new NamespaceEnsuredByAnEffect(path, description, persistence, provenance), provenance);

    ValueTask ISpaceTreeChangesOfEffects.EnsureVariable(NewVariable variable, CreatedByAnEffect provenance) =>
        ApplyTheTreeChangeAfterCreatingTheNamespacesItLacks(new VariableEnsuredByAnEffect(variable, provenance), provenance);

    ValueTask ISpaceTreeChangesOfEffects.DeleteVariable(VariablePath path) =>
        ApplyTheTreeChangeInTheGrainHoldingItsPath(new VariableDeletedByAnEffect(path));

    ValueTask ISpaceTreeChangesOfEffects.DeleteNamespace(VariablePath path) =>
        ApplyTheTreeChangeInTheGrainHoldingItsPath(new NamespaceDeletedByAnEffect(path));

    ValueTask ApplyTheTreeChangeAfterCreatingTheNamespacesItLacks(TreeChangeOfAnEffect change, CreatedByAnEffect provenance) =>
        OwnsThePath(change.ChangedPath)
            ? ApplyTheTreeChangeHere(change)
            : _topology.Directory.CallThePartitionOwningAfterCreatingTheNamespacesItLacks(
                SpaceId,
                change.ChangedPath,
                namespacePath => ApplyTheTreeChangeInTheGrainHoldingItsPath(new NamespaceEnsuredByAnEffect(namespacePath, "", InheritedValuesPersistence.Instance, provenance)),
                partition => partition.ApplyATreeChangeOfAnEffect(change));

    ValueTask ApplyTheTreeChangeInTheGrainHoldingItsPath(TreeChangeOfAnEffect change) =>
        OwnsThePath(change.ChangedPath)
            ? ApplyTheTreeChangeHere(change)
            : _topology.Directory.CallThePartitionOwning(SpaceId, change.ChangedPath, partition => partition.ApplyATreeChangeOfAnEffect(change));

    ValueTask ApplyTheTreeChangeHere(TreeChangeOfAnEffect change) => change.Value switch
    {
        NamespaceEnsuredByAnEffect ensured => EnsureTheNamespaceHere(ensured),
        VariableEnsuredByAnEffect ensured => EnsureTheVariableHere(ensured),
        VariableDeletedByAnEffect deleted => DeleteTheVariableHere(deleted.Path),
        NamespaceDeletedByAnEffect deleted => DeleteTheNamespaceHere(deleted.Path),
        _ => throw new ArgumentOutOfRangeException(nameof(change), "A tree change of an effect always holds one of its cases.")
    };

    async ValueTask EnsureTheNamespaceHere(NamespaceEnsuredByAnEffect ensured)
    {
        if (_space.IsANamespace(ensured.Path))
        {
            await EstablishTheGrainsThatAreMissingAt([ensured.Path]);
            return;
        }

        _space.RejectNamespacePathsThatCollideWithVariables([ensured.Path]);
        _functions.RejectPathsWhoseRootIsTheNameOfAFunction([ensured.Path]);
        ChildPartitions.RejectAPersistenceChosenForANamespaceOnTheGrainOfItsParent(ensured.Path, ensured.Persistence);
        await AddTheNamespaceSetByAnEffect(NamespaceDefinition.Create(ensured.Path, ensured.Description, ensured.Creator), ensured.Persistence, ensured.Creator);
    }

    async ValueTask EnsureTheVariableHere(VariableEnsuredByAnEffect ensured)
    {
        var existing = _space.FindVariable(ensured.Variable.Path);
        if (existing is not null && existing.IsAlreadyDefinedAs(ensured.Variable.Definition))
        {
            return;
        }

        existing?.RejectAChangeByAnEffectOfAnElementOfTheEditor();
        await AddOrReplaceTheVariableSetByAnEffect(ensured.Variable, ensured.Creator);
    }

    async ValueTask DeleteTheVariableHere(VariablePath path)
    {
        _space.RejectDeletingANamespaceAsAVariable(path);
        if (_space.FindVariable(path) is not { } variable)
        {
            return;
        }

        variable.RejectAChangeByAnEffectOfAnElementOfTheEditor();
        await RemoveVariables([path]);
    }

    async ValueTask DeleteTheNamespaceHere(VariablePath path)
    {
        _space.RejectDeletingAVariableAsANamespace(path);
        if (!_space.IsANamespace(path))
        {
            return;
        }

        await RejectRemovingByAnEffectWhatHoldsAnElementOfTheEditor(path);
        await RemoveNamespaces([path]);
    }

    ValueTask AddTheNamespaceSetByAnEffect(NamespaceDefinition definition, ValuesPersistenceChoice persistence, CreatedByAnEffect provenance) =>
        _effectCreationQuota.CreateWithinTheQuota(provenance, _space.NewElementsOfANewNamespaceAt(definition.Path), () =>
            AddTheNamespacesThenEstablishTheGrainsOfTheChildrenThatRunOnTheirOwn([definition], persistence));

    ValueTask AddOrReplaceTheVariableSetByAnEffect(NewVariable variable, CreatedByAnEffect provenance) =>
        _effectCreationQuota.CreateWithinTheQuota(provenance, _space.NewElementsOfAVariableAt(variable.Path), async () =>
            await AddTheVariables([variable], VariableConflictPolicy.Overwrite, provenance));
}
