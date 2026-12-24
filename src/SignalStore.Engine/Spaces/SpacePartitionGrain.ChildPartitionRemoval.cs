using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Tree.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    protected virtual bool CanBeFilledAgainAfterItsRemoval => true;

    protected async ValueTask ForgetEverythingAfterCheckingThatThePartitionHoldsNothingBelow(VariablePath namespacePath)
    {
        _space.RejectReleasingAPartitionThatHoldsSomething(namespacePath, ChildPartitions);
        RemoveEachNamespace([.. _space.NamespacesByPath.Keys]);
        await ForgetEverythingButTheEpochOfTheMessagesToOtherPartitions();
    }

    protected async ValueTask RejectRemovingByAnEffectWhatHoldsAnElementOfTheEditor(VariablePath namespacePath)
    {
        _space.RejectDeletingANamespaceThatHoldsAnElementOfTheEditor(namespacePath);
        await CallAFewTogether(ChildPartitions.ChildPartitionsAtOrBelow([namespacePath]), path => ChildPartitionAt(path).RejectRemovalByAnEffectIfItHoldsAnElementOfTheEditor());
    }

    protected async ValueTask RejectRemovingWhatAnotherPartitionReadsHereOrInAChildPartition(IReadOnlyList<VariablePath> namespacePaths)
    {
        RejectRemovingAVariableAnotherPartitionReads(_space.VariablesAtOrBelowAnyOf(namespacePaths));
        await CallAFewTogether(ChildPartitions.ChildPartitionsAtOrBelow(namespacePaths), path => ChildPartitionAt(path).RejectRemovalWhileAnotherGrainReadsItsVariables());
    }

    protected async ValueTask RemoveEverythingIncludingEveryChildPartition()
    {
        await RemoveTheChildPartitionsAtOrBelow([.. _space.NamespacesByPath.Keys]);
        using (_effectVariables.HoldTheAsynchronousRunsWhileTheTreeChanges())
        {
            RemoveEachVariable([.. _space.VariablesByPath.Keys]);
            RemoveEachNamespace([.. _space.NamespacesByPath.Keys]);
        }

        await _packages.DeleteEveryPackageOf(ScriptPackageSpaceKey, CancellationToken.None);
        await ForgetEverythingButTheEpochOfTheMessagesToOtherPartitions();
    }

    IReadOnlyList<VariablePath> FindTheVariablesToRemoveOrRejectIfStillUsed(IReadOnlyList<VariablePath> namespacePaths)
    {
        var removedVariables = _space.VariablesAtOrBelowAnyOf(namespacePaths);
        _space.RejectRemovingAVariableThatAStayingVariableUses(removedVariables);
        _actions.RejectRemovingAVariableAnActionUses(removedVariables);
        return removedVariables;
    }

    async ValueTask RemoveTheChildPartitionsAtOrBelow(IReadOnlyList<VariablePath> paths)
    {
        if (ChildPartitions.HoldsAChildPartitionOrAFlagAtOrBelow(paths))
        {
            await _changesOfTheChildPartitions.Run(async () =>
            {
                await RemoveEverythingInTheChildPartitions(ChildPartitions.ChildPartitionsAtOrBelow(paths));
                await SaveTheChildPartitions(ChildPartitions.WithoutTheNamespacesAtOrBelow(paths));
            });
        }
    }

    async ValueTask RemoveEverythingInTheChildPartitions(IReadOnlyList<VariablePath> childPartitions)
    {
        if (childPartitions.Count == 0)
        {
            return;
        }

        await SaveTheChildPartitions(ChildPartitions.WithTheNamespacesMovingAgain(childPartitions));
        await CallAFewTogether(childPartitions, path => ChildPartitionAt(path).RemoveEverythingAndReleaseFromItsParent());
        await UnregisterThePartitionsLoggingAFailure(childPartitions);
    }

    async ValueTask ForgetEverythingButTheEpochOfTheMessagesToOtherPartitions()
    {
        _watchedExistence.HandOverThePathsNoLongerHeldHere(static _ => false);
        _savedSpace.State = new SpaceGrainState
        {
            IsDeleted = !CanBeFilledAgainAfterItsRemoval,
            CrossGrainEpoch = _savedSpace.State.CrossGrainEpoch,
            PathsToStopFollowingByOwner = _savedSpace.State.PathsToStopFollowingByOwner,
            PathsToStopWatchingTheExistenceOfByOwner = _savedSpace.State.PathsToStopWatchingTheExistenceOfByOwner
        };
        await SaveTheSpaceThenItsVariableIndex();
        _openStreams.EndEveryStream();
        _followedVariables.StopObservingWhatNoPartitionFollows();
        if (!_outbox.HasMessagesToSend)
        {
            DeactivateOnIdle();
        }
    }
}
