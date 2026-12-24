using R3;
using SignalStore.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Disposal;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public ValueTask<AddVariablesResult> AddVariables(IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy) =>
        AddTheVariables(variables, conflictPolicy, CreatedByTheEditor.Instance);

    public async ValueTask<IReadOnlyList<VariableSnapshot>> CheckVariablesWithoutAddingThem(IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy)
    {
        var planBeforeTheOtherGrainsAnswer = PlanOrReject(variables, conflictPolicy);
        var variablesOfOtherGrains = await DescribeTheVariablesOfOtherPartitionsReadBy(planBeforeTheOtherGrainsAnswer.VariablesToAddOrReplace(), static (owner, paths) => owner.DescribeTheVariablesReadByACheck(paths));
        await RejectCyclesAcrossTheGrainsOfTheSpace(planBeforeTheOtherGrainsAnswer);

        var plan = PlanOrReject(variables, conflictPolicy);
        using var replicasOfTheCheck = _replicas.AddTheReplicasUntilDisposed(variablesOfOtherGrains);
        var checkedVariables = CreateTheVariablesOrReject(plan, CreatedByTheEditor.Instance);
        using var scriptsOfTheCheck = checkedVariables.CompiledScriptsReleasedWhenDisposed();
        return [.. checkedVariables.Select(static variable => variable.ToSnapshot())];
    }

    async ValueTask<AddVariablesResult> AddTheVariables(IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy, Provenance provenanceOfTheNewVariables)
    {
        var planBeforeTheOtherGrainsAnswer = PlanOrReject(variables, conflictPolicy);
        var variablesToReplicate = await DescribeTheVariablesOfOtherPartitionsToReplicateFor(planBeforeTheOtherGrainsAnswer.VariablesToAddOrReplace());
        using var undoneUnlessTheChangeIsAccepted = new DisposedUnlessCompleted();
        undoneUnlessTheChangeIsAccepted.Track(Disposable.Create(() => TellTheOwnersNotToDeliver(variablesToReplicate)));
        await SaveTheEpochOfThisActivationIfThereAreNewReplicas(variablesToReplicate);
        await RejectCyclesAcrossTheGrainsOfTheSpace(planBeforeTheOtherGrainsAnswer);

        var plan = PlanOrReject(variables, conflictPolicy);
        undoneUnlessTheChangeIsAccepted.Track(_replicas.AddTheReplicasUntilDisposed(variablesToReplicate));
        var variablesToAddOrReplace = CreateTheVariablesOrReject(plan, provenanceOfTheNewVariables);
        undoneUnlessTheChangeIsAccepted.Complete();
        _replicas.FollowTheReplicasOf(variablesToReplicate);
        PutInTheTree(variablesToAddOrReplace);
        StopReplicatingAndWatchingWhatNoScriptUses();
        SendTheMessagesToOtherPartitionsSoon();
        await SaveTheSpaceThenItsVariableIndex();
        await WatchTheExistenceOfThePathsOfOtherPartitionsCheckedByEffects();
        await PackageTheScriptsOfTheBatch(plan);
        return plan.ToResult();
    }

    AddVariablesPlan PlanOrReject(IReadOnlyList<NewVariable> variables, VariableConflictPolicy conflictPolicy)
    {
        RejectNewVariablesOwnedByAnotherPartition(variables);
        var plan = variables.PlanAgainst(_space, conflictPolicy);
        _space.RejectPathsThatCollideWithTheTree(plan.VariablesToAdd.Select(static variable => variable.Path));
        _functions.RejectPathsWhoseRootIsTheNameOfAFunction(plan.VariablesToAdd.Select(static variable => variable.Path));
        _functions.RejectElementsBoundToABodyTheyDoNotMatch(plan.VariablesToAddOrReplace());
        _savedSpace.State.ChildPartitions.RejectVariablesDirectlyBelowANamespaceWhoseEveryChildRunsOnItsOwnGrain(plan.VariablesToAdd.Select(static variable => variable.Path));
        plan.RejectComputedInACycle(_space);
        return plan;
    }

    List<SpaceVariableSignalModel> CreateTheVariablesOrReject(AddVariablesPlan plan, Provenance provenanceOfTheNewVariables)
    {
        plan.RejectComputedWithMissingDependencies(_space);
        plan.RejectEffectsThatBreakTheRulesOfTheSpace(_space);
        plan.RejectEffectsThatDoNotCompile(_space, _effectCompiler, _functionCatalog.Catalog.Signatures);
        var now = _timeProvider.GetUtcNow();
        var firstEvaluationsOfTheComputed = _computedVariables.EvaluateTheComputedOfTheBatchForTheFirstTime(plan, now);
        using var compiledScriptsUnlessCreated = new DisposedUnlessCompleted();
        compiledScriptsUnlessCreated.Track(Disposable.Create(() => FirstEvaluationOfTheComputedOfABatch.ReleaseTheCompiledScriptsOf(firstEvaluationsOfTheComputed.Values)));
        var startingBaselinesOfTheEffects = plan.StartingBaselinesOfTheEffects(_space, firstEvaluationsOfTheComputed);
        var variables = plan.CreateTheSignalModels(_space, provenanceOfTheNewVariables, firstEvaluationsOfTheComputed, startingBaselinesOfTheEffects, now);
        compiledScriptsUnlessCreated.Complete();
        return variables;
    }

    void PutInTheTree(List<SpaceVariableSignalModel> variables)
    {
        using (_effectVariables.HoldTheAsynchronousRunsWhileTheTreeChanges())
        {
            AddOrReplaceEachVariable(variables);
            CreateTheMissingAncestorsOfEach(variables);
            StartFollowingEveryScriptOf(variables);
        }
    }
}
