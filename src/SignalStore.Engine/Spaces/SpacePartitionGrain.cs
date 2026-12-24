using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using R3;
using SignalsDotnet;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Spaces.Actions;
using SignalStore.Engine.Spaces.Computed;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Spaces.CronJobs;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Effects;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Existence;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Protocol;
using SignalStore.Engine.Spaces.Protocol.Outbox;
using SignalStore.Engine.Spaces.Replicas;
using SignalStore.Engine.Spaces.Stopping.Abstractions;
using SignalStore.Engine.Spaces.Streaming;
using SignalStore.Engine.Spaces.Tree;
using SignalStore.Engine.Spaces.Tree.Abstractions;
using SignalStore.Engine.Spaces.Tree.Helpers;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Spaces.VariableIndex;
using SignalStore.Engine.Spaces.VariableIndex.Abstractions;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain : Grain, ISpacePartition, IRemindable, ISpaceTreeChangesOfEffects, IGrainToldThatItStartsToStop
{
    public const string StateName = "space";

    readonly SavedSpaceOfAPartition _savedSpace;
    readonly TimeProvider _timeProvider;
    readonly SpaceSignalModel _space = new();
    readonly SavedSpaceWriter _savedSpaceWriter;
    readonly SpaceValuesSaveSchedule _saveSchedule;
    readonly SpaceComputedVariables _computedVariables;
    readonly SpaceEffectScripts _effectScripts;
    readonly SpaceEffectVariables _effectVariables;
    readonly SpaceCronJobs _cronJobs;
    readonly SpaceFunctions _functions;
    readonly SpaceActions _actions;
    readonly SpaceFunctionCatalogInUse _functionCatalog = new();
    readonly SpaceWakeUpReminder _wakeUp;
    readonly EffectScriptCompiler _effectCompiler;
    readonly EffectCreationQuota _effectCreationQuota;
    readonly Lazy<SpacePartitionIdentity> _partitionIdentity;
    readonly ChildPartitionRoutingOfTheSavedChildren _childPartitionRouting = new();
    readonly SpacePartitionTopology _topology;
    readonly ScriptPackageStoreToleratingFailures _packages;
    readonly ILogger _logger;
    readonly CrossPartitionOutbox _outbox = new();
    readonly CrossGrainOrderSource _crossGrainOrders;
    readonly SpaceVariableReplicas _replicas;
    readonly SpaceFollowedVariables _followedVariables;
    readonly RemoteWritesToOtherPartitions _remoteWrites;
    readonly ExistenceOfThePathsOfOtherPartitions _existenceOfOtherPartitions;
    readonly ExistenceWatchedByOtherPartitions _watchedExistence;
    readonly SpaceWakeUpReasonSwitch _wakeUpForTheMessagesToOtherPartitions;
    readonly VariableIndexOfAPartition _variableIndex;
    readonly OpenStreamsOfAGrain _openStreams = new();
    readonly CancellationTokenSource _startOfTheStop = new();
    readonly LaterTurnScheduledOnce _sendOfTheMessages;
    readonly LaterTurnScheduledOnce _searchForTheOwnersOfTheCheckedPaths;
    readonly LaterTurnScheduledOnce _workLeftByTheActivation;
    DateTimeOffset _activationStartedAt;

    protected SpacePartitionGrain(IPersistentState<SpaceGrainState> storedSpace, TimeProvider timeProvider, SpaceScriptCompilersAndPackages scripts, SpacePartitionTopology topology, IVariableIndexStore variableIndex, IOptions<EffectCreationLimitsOptions> effectCreationLimits, ILogger logger)
    {
        _partitionIdentity = new Lazy<SpacePartitionIdentity>(IdentifyThisPartition);
        _topology = topology;
        _packages = scripts.Packages;
        _logger = logger;
        _savedSpace = new SavedSpaceOfAPartition(storedSpace);
        _timeProvider = timeProvider;
        _effectCompiler = scripts.EffectCompiler;
        _savedSpaceWriter = new SavedSpaceWriter(_savedSpace, _space);
        _saveSchedule = new SpaceValuesSaveSchedule(this, timeProvider, _savedSpace, _savedSpaceWriter);
        _computedVariables = new SpaceComputedVariables(this, _space, scripts.ComputedCompiler, scripts.ComputedPackages, _functionCatalog, timeProvider, _savedSpaceWriter.MarkStale, _saveSchedule.SaveTheValuesIfThePolicyAsksForIt);
        _wakeUp = new SpaceWakeUpReminder(this, timeProvider, logger);
        _effectScripts = new SpaceEffectScripts(_space, scripts.EffectPackages, _functionCatalog);
        _effectVariables = new SpaceEffectVariables(this, _space, this, this, scripts.EffectCompiler, _functionCatalog, timeProvider, _saveSchedule, _wakeUp.SwitchFor(SpaceWakeUpReason.EffectsWaitingToRun), logger);
        _cronJobs = new SpaceCronJobs(this, _space, timeProvider, _saveSchedule, _wakeUp.SwitchFor(SpaceWakeUpReason.CronJobs));
        _functions = new SpaceFunctions(_savedSpace, _space, _savedSpaceWriter, scripts.FunctionCatalogPackages, _functionCatalog, logger);
        _actions = new SpaceActions(_savedSpace, _space, _savedSpaceWriter, _saveSchedule, timeProvider, scripts.ActionCompiler, scripts.ActionPackages, _functionCatalog);
        _effectCreationQuota = new EffectCreationQuota(_savedSpace, CountTheLiveElementsCreatedByEffectsInThisPartition, timeProvider, effectCreationLimits.Value);
        _crossGrainOrders = new CrossGrainOrderSource(_savedSpace, _savedSpaceWriter.SaveTheSpaceNow);
        _replicas = new SpaceVariableReplicas(_space, _savedSpace, _savedSpaceWriter, _outbox);
        _followedVariables = new SpaceFollowedVariables(_space, _savedSpace, _outbox, _crossGrainOrders, SendTheMessagesToOtherPartitionsSoon);
        _remoteWrites = new RemoteWritesToOtherPartitions(_savedSpace, _savedSpaceWriter, _outbox, _crossGrainOrders, WriteValue, timeProvider, LogARemoteWriteThatCannotBeApplied, SendTheMessagesToOtherPartitionsSoon);
        _existenceOfOtherPartitions = new ExistenceOfThePathsOfOtherPartitions(_space, _savedSpace, _savedSpaceWriter, _outbox, OwnsThePath, FindTheOwnersOfTheCheckedPathsSoon);
        _watchedExistence = new ExistenceWatchedByOtherPartitions(_space, _savedSpace, _outbox, _crossGrainOrders, SendTheMessagesToOtherPartitionsSoon);
        _wakeUpForTheMessagesToOtherPartitions = _wakeUp.SwitchFor(SpaceWakeUpReason.MessagesToOtherPartitions);
        _variableIndex = new VariableIndexOfAPartition(_partitionIdentity, _space, _savedSpace, _savedSpaceWriter, variableIndex, _wakeUp.SwitchFor(SpaceWakeUpReason.TreePathsToIndex), logger);
        _sendOfTheMessages = new LaterTurnScheduledOnce(this, SendTheMessagesToOtherPartitions, interleavesWithOtherTurns: true);
        _searchForTheOwnersOfTheCheckedPaths = new LaterTurnScheduledOnce(this, WatchTheExistenceOfThePathsOfOtherPartitionsCheckedByEffects, interleavesWithOtherTurns: false);
        _workLeftByTheActivation = new LaterTurnScheduledOnce(this, FinishTheWorkLeftByTheActivation, interleavesWithOtherTurns: false);
    }

    protected SpacePartitionIdentity PartitionIdentity => _partitionIdentity.Value;

    protected SpaceGrainState SavedState => _savedSpace.State;

    protected abstract SpacePartitionIdentity IdentifyThisPartition();

    public override async Task OnActivateAsync(CancellationToken cancellationToken)
    {
        _activationStartedAt = _timeProvider.GetUtcNow();
        await _functions.PrepareTheSavedFunctionsFromTheirPackageOrCompileThem(PartitionIdentity.SpaceId, cancellationToken);
        RestoreTheSavedTree();
        _replicas.RestoreTheSavedReplicas();
        _existenceOfOtherPartitions.RestoreTheSavedExistenceReplicas();
        _remoteWrites.RestoreTheWritesStillToDeliver();
        await SaveTheEpochOfThisActivationIfItTalksToOtherPartitions();
        await _computedVariables.PrepareEveryComputedFromItsPackagesOrCompileIt(ScriptPackageSpaceKey, cancellationToken);
        await _effectScripts.PrepareEveryEffectFromItsPackagesOrCompileIt(ScriptPackageSpaceKey, cancellationToken);
        await _actions.PrepareEverySavedActionFromItsPackageOrCompileIt(ScriptPackageSpaceKey, cancellationToken);
        _cronJobs.RecoverTheOccurrencesMissedWhileTheSpaceWasAsleep(_space.VariablesByPath.Values);
        StartFollowingEveryScriptOf([.. _space.VariablesByPath.Values]);
        StopReplicatingAndWatchingWhatNoScriptUses();
        _replicas.SendAgainTheSavedStops();
        _existenceOfOtherPartitions.SendAgainTheSavedStops();
        _replicas.AskTheOwnersToDeliverEveryReplicaAgain();
        _existenceOfOtherPartitions.AskTheOwnersToDeliverEveryExistenceAgain();
        _followedVariables.StartObservingEverySavedFollowedPath();
        _watchedExistence.StartObservingEverySavedWatchedPath();
        SendTheMessagesToOtherPartitionsSoon();
        _workLeftByTheActivation.ScheduleUnlessScheduled();
    }

    public override async Task OnDeactivateAsync(DeactivationReason reason, CancellationToken cancellationToken)
    {
        await _wakeUp.LeaveItRegisteredIfItIsNeededBeforeTheGrainStops(cancellationToken);
        _cronJobs.Dispose();
        _effectVariables.Dispose();
        _followedVariables.Dispose();
        _watchedExistence.Dispose();
        try
        {
            await SaveTheStaleValuesBeforeStopping(reason);
        }
        finally
        {
            _actions.Dispose();
            _computedVariables.Dispose();
            _functionCatalog.Dispose();
        }
    }

    public async ValueTask<WriteValuesResult> WriteValues(IReadOnlyList<ValueWrite> writes)
    {
        RejectWritesOwnedByAnotherPartition(writes);
        var outcomes = WriteEachValue(writes);
        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
        return new WriteValuesResult(outcomes);
    }

    public async ValueTask<WriteValuesResult> WriteJsonValues(IReadOnlyList<JsonValueWrite> writes)
    {
        RejectPathsOwnedByAnotherPartition(writes, static write => write.Path);
        var outcomes = WriteEachJsonValue(writes);
        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
        return new WriteValuesResult(outcomes);
    }

    public async ValueTask ChangeMetadata(IReadOnlyList<VariableMetadataChange> changes)
    {
        RejectPathsOwnedByAnotherPartition(changes, static change => change.Path);
        ChangeTheMetadataOfEachVariable(changes);
        await SaveTheSpaceThenItsVariableIndex();
    }

    public async ValueTask ResetVariables(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        ResetEachVariable(_space.FindEveryVariableOrReject(paths).RejectVariablesThatOnlyTheirScriptChanges());
        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
    }

    public async ValueTask RemoveVariables(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        RejectRemovingAVariableAnotherPartitionReads(paths);
        _space.RejectRemovingAVariableThatAStayingVariableUses(paths);
        _actions.RejectRemovingAVariableAnActionUses(paths);
        using (_effectVariables.HoldTheAsynchronousRunsWhileTheTreeChanges())
        {
            RemoveEachVariable(paths);
        }

        await SaveTheSpaceThenItsVariableIndex();
    }

    public ValueTask<IReadOnlyList<VariableSnapshot>> GetVariables(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        return ValueTask.FromResult<IReadOnlyList<VariableSnapshot>>(_space.SnapshotsOf(paths));
    }

    public async ValueTask SetNamespaces(IReadOnlyList<NewNamespace> namespaces)
    {
        var paths = namespaces.Select(static definition => definition.Path).ToList();
        RejectPathsOwnedByAnotherPartition(paths);
        _space.RejectNamespacePathsThatCollideWithVariables(paths);
        _functions.RejectPathsWhoseRootIsTheNameOfAFunction(paths);
        await AddTheNamespacesThenEstablishTheGrainsOfTheChildrenThatRunOnTheirOwn(namespaces.Select(DefinitionOfTheNamespaceSetInTheEditor).ToList(), InheritedValuesPersistence.Instance);
    }

    public async ValueTask RemoveNamespaces(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        _space.RejectPathsThatAreNotNamespaces(paths);
        FindTheVariablesToRemoveOrRejectIfStillUsed(paths);
        await RejectRemovingWhatAnotherPartitionReadsHereOrInAChildPartition(paths);
        await RemoveTheChildPartitionsAtOrBelow(paths);
        var removedVariables = FindTheVariablesToRemoveOrRejectIfStillUsed(paths);
        using (_effectVariables.HoldTheAsynchronousRunsWhileTheTreeChanges())
        {
            RemoveEachVariable(removedVariables);
            RemoveEachNamespace(_space.NamespacesAtOrBelowAnyOf(paths));
        }

        await SaveTheSpaceThenItsVariableIndex();
    }

    public ValueTask<IReadOnlyList<SpaceTreeChild>> GetTreeChildren(TreeParent parent)
    {
        RejectChildrenOwnedByAnotherPartition(parent);
        return ValueTask.FromResult(_space.ChildrenOf(parent, ChildPartitions.GrainOf));
    }

    public void EndWhatWouldDelayTheStop()
    {
        _openStreams.EndEveryStream();
        _startOfTheStop.CancelAsync().Ignore();
    }

    public ValueTask SetAction(ActionDefinition action) => _actions.SetAction(action, ScriptPackageSpaceKey);

    public ValueTask RemoveAction(ActionName name) => _actions.RemoveAction(name);

    public ValueTask<IReadOnlyList<ActionDefinition>> GetActions() => ValueTask.FromResult(_actions.ActionsInNameOrder);

    public async ValueTask<IReadOnlyList<ActionOutcome>> InvokeActions(IReadOnlyList<ActionInvocation> invocations)
    {
        var outcomes = await _actions.InvokeActions(invocations);
        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
        return outcomes;
    }

    public async Task ReceiveReminder(string reminderName, TickStatus status)
    {
        SendTheMessagesToOtherPartitionsSoon();
        FindTheOwnersOfTheCheckedPathsSoonIfSomeAreMissing();
        await _variableIndex.WriteTheChangesLeftByAnEarlierFailure();
        _wakeUp.NoteATickAndRemoveItIfNothingNeedsIt();
    }

    async ValueTask SaveTheSpaceThenItsVariableIndex()
    {
        await _savedSpaceWriter.SaveTheSpaceNow();
        await _variableIndex.WriteTheSavedChangesOrTryAgainAtTheNextWakeUp();
    }

    async ValueTask PackageTheScriptsOfTheBatch(AddVariablesPlan plan)
    {
        if (plan.ComputedOfTheBatchInDependencyOrder().Any())
        {
            await _computedVariables.PackageTheComputedNoPackageCoversYet(ScriptPackageSpaceKey, CancellationToken.None);
        }

        if (plan.AddsOrReplacesAnEffect())
        {
            await _effectScripts.PackageTheEffectsNoPackageCoversYet(ScriptPackageSpaceKey, CancellationToken.None);
        }
    }

    void StartFollowingEveryScriptOf(IReadOnlyList<SpaceVariableSignalModel> variables)
    {
        foreach (var variable in variables)
        {
            _replicas.CountTheReplicasReadBy(variable);
        }

        _computedVariables.StartFollowingTheDependenciesOfEveryComputed(variables);
        _cronJobs.StartFollowingEveryCronJob(variables);
        _effectVariables.StartFollowingTheDependenciesOfEveryEffect(variables);
    }

    void StopFollowingEveryScriptOf(VariablePath path)
    {
        if (_space.FindVariable(path) is { } followed)
        {
            _replicas.ForgetTheReplicasReadBy(followed);
        }

        _computedVariables.StopFollowingTheDependenciesOf(path);
        _effectVariables.StopFollowingTheDependenciesOf(path);
        _cronJobs.StopFollowing(path);
    }

    void RestoreTheSavedTree()
    {
        foreach (var saved in _savedSpace.State.NamespacesByPath.Values)
        {
            _space.AddOrReplaceNamespace(saved);
        }

        _space.NamespaceChanged += _variableIndex.NoteThatANamespaceChanged;
        foreach (var saved in _savedSpace.State.VariablesByPath.Values)
        {
            _space.AddOrReplaceVariable(saved.ToSignalModel());
        }

        CreateTheMissingAncestorsOfEach([.. _space.VariablesByPath.Values]);
    }

    void CreateTheMissingAncestorsOfEach(IReadOnlyList<SpaceVariableSignalModel> variables)
    {
        foreach (var variable in variables)
        {
            _space.CreateTheMissingAncestorsOf(variable.Path, variable.Metadata.Provenance);
        }
    }

    NamespaceDefinition DefinitionOfTheNamespaceSetInTheEditor(NewNamespace requested) =>
        _space.NamespacesByPath.TryGetValue(requested.Path, out var existing)
            ? existing.WithDescription(requested.Description ?? existing.Description)
            : NamespaceDefinition.Create(requested.Path, requested.Description ?? "", CreatedByTheEditor.Instance);

    void AddOrReplaceEachNamespaceWithItsAncestors(IReadOnlyList<NamespaceDefinition> definitions)
    {
        using var asynchronousEffectRunsHeld = _effectVariables.HoldTheAsynchronousRunsWhileTheTreeChanges();
        foreach (var definition in definitions)
        {
            _space.AddOrReplaceNamespace(definition);
            _space.CreateTheMissingAncestorsOf(definition.Path, definition.Provenance);
        }
    }

    void RemoveEachNamespace(IReadOnlyList<VariablePath> paths)
    {
        foreach (var path in paths)
        {
            _space.RemoveNamespace(path);
        }
    }

    void AddOrReplaceEachVariable(IReadOnlyList<SpaceVariableSignalModel> variables)
    {
        using (Signal.BatchScope())
        {
            foreach (var variable in variables)
            {
                StopFollowingEveryScriptOf(variable.Path);
                _space.AddOrReplaceVariable(variable);
                _savedSpaceWriter.MarkStale(variable.Path);
            }
        }

        _variableIndex.NoteThatTheTreeChangedAt([.. variables.Select(static variable => variable.Path)]);
    }

    WriteOutcome[] WriteEachValue(IReadOnlyList<ValueWrite> writes)
    {
        var now = _timeProvider.GetUtcNow();
        var outcomes = new WriteOutcome[writes.Count];
        using (Signal.BatchScope())
        {
            for (var index = 0; index < writes.Count; index++)
            {
                outcomes[index] = WriteValue(writes[index], now);
            }
        }

        return outcomes;
    }

    WriteOutcome[] WriteEachJsonValue(IReadOnlyList<JsonValueWrite> writes)
    {
        var now = _timeProvider.GetUtcNow();
        var outcomes = new WriteOutcome[writes.Count];
        using (Signal.BatchScope())
        {
            for (var index = 0; index < writes.Count; index++)
            {
                outcomes[index] = WriteJsonValue(writes[index], now);
            }
        }

        return outcomes;
    }

    WriteOutcome WriteJsonValue(JsonValueWrite write, DateTimeOffset now)
    {
        if (_space.FindVariable(write.Path) is not { } variable)
        {
            return RejectedAsTheVariableIsMissing.Instance;
        }

        return variable.ValueType.ReadFromReceivedValue(write.Value).Value switch
        {
            ValueReadFromJson read => WriteValueOf(variable, read.Value, write.Time, now),
            RejectedVariableValue rejected => new RejectedWrite($"{write.Path}: {rejected.Reason}"),
            _ => throw new ArgumentOutOfRangeException(nameof(write))
        };
    }

    void ChangeTheMetadataOfEachVariable(IReadOnlyList<VariableMetadataChange> changes)
    {
        var now = _timeProvider.GetUtcNow();
        var variables = _space.FindEveryVariableOrReject([.. changes.Select(static change => change.Path)]);
        var newMetadata = changes.Select((change, index) => variables[index].Metadata.WithDescriptionAndTags(change.Description, change.Tags, now)).ToList();
        for (var index = 0; index < variables.Count; index++)
        {
            variables[index].ChangeMetadata(newMetadata[index]);
            _savedSpaceWriter.MarkStale(variables[index].Path);
        }

        _variableIndex.NoteThatTheTreeChangedAt([.. variables.Select(static variable => variable.Path)]);
    }

    WriteOutcome WriteValue(ValueWrite write, DateTimeOffset now) =>
        _space.FindVariable(write.Path) is { } variable
            ? WriteValueOf(variable, write.Value, write.Time, now)
            : RejectedAsTheVariableIsMissing.Instance;

    WriteOutcome WriteValueOf(SpaceVariableSignalModel variable, VariableValue value, MeasurementTime time, DateTimeOffset now)
    {
        if (!time.TryChooseAChangeTimeNewerThan(variable.LastWrittenAtOrTheBeginningOfTime, _activationStartedAt, now, out var valueChangedAt))
        {
            return IgnoredAsOlderThanTheCurrentValue.Instance;
        }

        var outcome = variable.ChangeValue(value, valueChangedAt);
        if (outcome.Value is Written)
        {
            _savedSpaceWriter.MarkStale(variable.Path);
        }

        return outcome;
    }

    void ResetEachVariable(List<SpaceVariableSignalModel> variables)
    {
        var now = _timeProvider.GetUtcNow();
        using (Signal.BatchScope())
        {
            foreach (var variable in variables)
            {
                variable.ResetToTheStartValue(now);
                _savedSpaceWriter.MarkStale(variable.Path);
            }
        }
    }

    void RemoveEachVariable(IReadOnlyList<VariablePath> paths)
    {
        using (Signal.BatchScope())
        {
            foreach (var path in paths)
            {
                StopFollowingEveryScriptOf(path);
                _space.RemoveVariable(path);
                _savedSpaceWriter.MarkStale(path);
            }
        }

        _variableIndex.NoteThatTheTreeChangedAt(paths);
        StopReplicatingAndWatchingWhatNoScriptUses();
        SendTheMessagesToOtherPartitionsSoon();
    }

    int CountTheLiveElementsCreatedByEffectsInThisPartition() =>
        _space.NumberOfLiveElementsCreatedByEffects - PartitionIdentity.NamespacesCopiedFromTheParentCreatedByAnEffect(_space.NamespacesByPath);

    Guid ScriptPackageSpaceKey => PartitionIdentity.ScriptPackageSpaceKey;
}
