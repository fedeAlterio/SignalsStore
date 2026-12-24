using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Partitions.Helpers;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Existence.Helpers;
using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.Partitions.Helpers;
using SignalStore.Engine.Spaces.Protocol.Helpers;
using SignalStore.Engine.Spaces.Replicas;
using SignalStore.Engine.Spaces.Replicas.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    public ValueTask<VariablesDescribedByTheirOwner> DescribeTheVariablesToReplicateFor(SpacePartitionIdentity consumer, IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        _followedVariables.ExpectTheFollowOf(consumer, paths);
        return ValueTask.FromResult(_space.DescribeTheVariablesToReplicateAt(paths, PartitionIdentity));
    }

    public ValueTask<VariablesDescribedByTheirOwner> DescribeTheVariablesReadByACheck(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        return ValueTask.FromResult(_space.DescribeTheVariablesToReplicateAt(paths, PartitionIdentity));
    }

    public ValueTask<ExistenceDescribedByTheOwner> DescribeTheExistenceOf(IReadOnlyList<VariablePath> paths)
    {
        RejectPathsOwnedByAnotherPartition(paths);
        return ValueTask.FromResult(_space.DescribeTheExistenceAt(paths, PartitionIdentity));
    }

    public async ValueTask ReceiveTheMessagesOfAnotherPartition(SpacePartitionIdentity sender, MessagesBetweenPartitions messages)
    {
        if (!HoldsItsNamespace)
        {
            await AnswerAsAGrainThatNoLongerHoldsItsNamespace(sender, messages);
            return;
        }

        await StopDeliveringTo(sender, messages.PathsToStopFollowing);
        await StartDeliveringTo(sender, messages.PathsToFollow);
        _replicas.ApplyTheChangesDeliveredBy(sender, messages.ReplicaChanges);
        _remoteWrites.ApplyTheWritesOf(sender, messages.Writes);
        await StopWatchingTheExistenceFor(sender, messages.PathsToStopWatchingTheExistenceOf);
        await StartWatchingTheExistenceFor(sender, messages.PathsToWatchTheExistenceOf);
        _existenceOfOtherPartitions.ApplyTheExistenceChangesDeliveredBy(sender, messages.ExistenceChanges);
        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
        SendTheMessagesToOtherPartitionsSoon();
    }

    protected virtual bool HoldsItsNamespace => true;

    void IVariablesOfOtherPartitions.WriteTheReplicatedVariableAtItsOwner(VariableReplicaSignalModel replica, VariableValue value) =>
        _remoteWrites.WriteAtTheOwner(replica, value);

    void LogARemoteWriteThatCannotBeApplied(RemoteWrite write, string reason) =>
        _logger.LogWarning("An effect of another grain of space {SpaceId} wrote {Path}, which cannot take the value: {Reason}", SpaceId, write.Path, reason);

    bool HasWorkLeftWithOtherPartitions => _outbox.HasMessagesToSend || _existenceOfOtherPartitions.HasPathsWhoseOwnerIsToFind;

    void KeepTheSpaceAwakeWhileWorkIsLeftWithOtherPartitions() => _wakeUpForTheMessagesToOtherPartitions.KeepTheSpaceAwakeWhile(HasWorkLeftWithOtherPartitions);

    void FindTheOwnersOfTheCheckedPathsSoon()
    {
        KeepTheSpaceAwakeWhileWorkIsLeftWithOtherPartitions();
        _searchForTheOwnersOfTheCheckedPaths.ScheduleUnlessScheduled();
    }

    void FindTheOwnersOfTheCheckedPathsSoonIfSomeAreMissing()
    {
        if (_existenceOfOtherPartitions.HasPathsWhoseOwnerIsToFind)
        {
            FindTheOwnersOfTheCheckedPathsSoon();
        }
    }

    void SendTheMessagesToOtherPartitionsSoon()
    {
        KeepTheSpaceAwakeWhileWorkIsLeftWithOtherPartitions();
        if (_outbox.HasMessagesWaitingForADestinationWithNothingInFlight)
        {
            _sendOfTheMessages.ScheduleUnlessScheduled();
        }
    }

    void StopReplicatingAndWatchingWhatNoScriptUses()
    {
        _replicas.StopReplicatingWhatNoScriptReads();
        if (_existenceOfOtherPartitions.HasReplicas)
        {
            _existenceOfOtherPartitions.StopWatchingWhatNoEffectChecks(_effectVariables.PathsCheckedByEveryEffect());
        }
    }

    async ValueTask TellTheWatchersOfTheExistenceAboutTheNewOwnersOfThePaths()
    {
        _existenceOfOtherPartitions.TellThatTheOwnershipOfThePathsChanged();
        if (_watchedExistence.HandOverThePathsNoLongerHeldHere(path => OwnsThePath(path) || IsStrictlyBelowANamespaceMovingToItsOwnGrain(path)))
        {
            await _savedSpaceWriter.SaveTheSpaceNow();
        }
    }

    void TellTheOwnersNotToDeliver(IReadOnlyList<VariablesDescribedByTheirOwner> describedByEachOwner)
    {
        _replicas.StopFollowingTheReplicasOf(describedByEachOwner);
        SendTheMessagesToOtherPartitionsSoon();
    }

    ValueTask<IReadOnlyList<VariablesDescribedByTheirOwner>> DescribeTheVariablesOfOtherPartitionsToReplicateFor(IEnumerable<NewVariable> variables)
    {
        var consumer = PartitionIdentity;
        return DescribeTheVariablesOfOtherPartitionsReadBy(variables, (owner, paths) => owner.DescribeTheVariablesToReplicateFor(consumer, paths));
    }

    async ValueTask<IReadOnlyList<VariablesDescribedByTheirOwner>> DescribeTheVariablesOfOtherPartitionsReadBy(IEnumerable<NewVariable> variables, Func<ISpacePartition, IReadOnlyList<VariablePath>, ValueTask<VariablesDescribedByTheirOwner>> describeInTheOwner)
    {
        if (OwnsEveryPath)
        {
            return [];
        }

        var paths = _replicas.PathsWithoutAReplicaAmong(variables.SelectMany(static variable => variable.Definition.PathsTheScriptUsesAt(variable.Path)).Where(path => !OwnsThePath(path)));
        if (paths.Count == 0)
        {
            return [];
        }

        var describedByEachOwner = await _topology.Directory.CallTheOwnersOf(SpaceId, paths, static path => path, describeInTheOwner);
        return [.. describedByEachOwner.Select(static described => described.Result)];
    }

    async ValueTask WatchTheExistenceOfThePathsOfOtherPartitionsCheckedByEffects()
    {
        var paths = _existenceOfOtherPartitions.TakeThePathsWhoseOwnerIsToFind();
        if (paths.Count == 0)
        {
            return;
        }

        try
        {
            var describedByEachOwner = await _topology.Directory.CallTheOwnersOf(SpaceId, paths, static path => path, static (owner, ownedPaths) => owner.DescribeTheExistenceOf(ownedPaths));
            foreach (var described in describedByEachOwner)
            {
                _existenceOfOtherPartitions.WatchTheExistenceDescribedBy(described.Result);
            }

            await _savedSpaceWriter.SaveTheSpaceNow();
        }
        catch (Exception failure)
        {
            _logger.LogWarning(failure, "A grain of space {SpaceId} did not find the grains holding the paths its effects check: it looks for them again at its next wake-up.", SpaceId);
            _existenceOfOtherPartitions.FindAgainTheOwnersNotFound(paths);
        }

        SendTheMessagesToOtherPartitionsSoon();
    }
    async ValueTask SendTheMessagesToOtherPartitions()
    {
        await Task.WhenAll(_outbox.TakeTheDestinationsReadyToSend().Select(destination => SendEverythingWaitingFor(destination).AsTask()));
        KeepTheSpaceAwakeWhileWorkIsLeftWithOtherPartitions();
    }
    async ValueTask SendEverythingWaitingFor(SpacePartitionIdentity destination)
    {
        while (_outbox.TryTakeTheNextBatchFor(destination, out var batch))
        {
            try
            {
                await GrainFactory.GetPartition(destination).ReceiveTheMessagesOfAnotherPartition(PartitionIdentity, batch).AsTask().WaitAsync(_startOfTheStop.Token);
                _remoteWrites.ForgetTheDelivered(destination, batch.Writes);
                _savedSpace.State = _savedSpace.State.WithoutTheDeliveredStops(destination, batch);
            }
            catch (Exception failure)
            {
                _logger.LogWarning(failure, "A grain of space {SpaceId} did not deliver its messages to another grain of the space: they wait for its next message or wake-up.", SpaceId);
                var hasNewerMessages = _outbox.HasMessagesNewerThanTheBatchInFlightTo(destination);
                _outbox.PutBackTheUndeliveredBatch(destination, batch);
                if (hasNewerMessages)
                {
                    SendTheMessagesToOtherPartitionsSoon();
                }

                return;
            }
        }

        _outbox.FinishSendingTo(destination);
    }

    async ValueTask StartDeliveringTo(SpacePartitionIdentity consumer, IReadOnlyList<VariablePath> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        _followedVariables.StopExpectingTheFollowOf(consumer, paths);
        await _crossGrainOrders.SaveWithTheEpochOfThisActivation(saved => saved.WithTheConsumerFollowing(consumer, paths));
        foreach (var path in paths)
        {
            _followedVariables.DeliverTheCurrentStateTo(consumer, path);
        }
    }

    async ValueTask StopDeliveringTo(SpacePartitionIdentity consumer, IReadOnlyList<VariablePath> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        _followedVariables.StopExpectingTheFollowOf(consumer, paths);
        _savedSpace.State = _savedSpace.State.WithTheConsumerNoLongerFollowing(consumer, paths);
        _followedVariables.StopObservingWhatNoPartitionFollows();
        await _savedSpaceWriter.SaveTheSpaceNow();
    }

    async ValueTask StartWatchingTheExistenceFor(SpacePartitionIdentity watcher, IReadOnlyList<VariablePath> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        var heldPaths = paths.Where(OwnsThePath).ToList();
        await _crossGrainOrders.SaveWithTheEpochOfThisActivation(saved => saved.WithTheWatcherOfTheExistence(watcher, heldPaths));
        foreach (var path in paths)
        {
            if (OwnsThePath(path))
            {
                _watchedExistence.DeliverTheCurrentExistenceTo(watcher, path);
            }
            else
            {
                _watchedExistence.TellTheWatcherThatThePathIsNoLongerHeldHere(watcher, path);
            }
        }
    }

    async ValueTask StopWatchingTheExistenceFor(SpacePartitionIdentity watcher, IReadOnlyList<VariablePath> paths)
    {
        if (paths.Count == 0)
        {
            return;
        }

        _savedSpace.State = _savedSpace.State.WithoutTheWatcherOfTheExistence(watcher, paths);
        _watchedExistence.StopObservingWhatNoPartitionWatches();
        await _savedSpaceWriter.SaveTheSpaceNow();
    }

    async ValueTask AnswerAsAGrainThatNoLongerHoldsItsNamespace(SpacePartitionIdentity sender, MessagesBetweenPartitions messages)
    {
        foreach (var change in messages.ReplicaChanges)
        {
            _outbox.StopFollowing(sender, change.Path);
        }

        foreach (var change in messages.ExistenceChanges)
        {
            _outbox.StopWatchingTheExistenceOf(sender, change.Path);
        }

        if (messages.PathsToFollow.Count > 0 || messages.PathsToWatchTheExistenceOf.Count > 0)
        {
            await _crossGrainOrders.SaveTheEpochOfThisActivation();
            foreach (var path in messages.PathsToFollow)
            {
                _followedVariables.TellTheConsumerThatThePathIsNoLongerHeldHere(sender, path);
            }

            foreach (var path in messages.PathsToWatchTheExistenceOf)
            {
                _watchedExistence.TellTheWatcherThatThePathIsNoLongerHeldHere(sender, path);
            }
        }

        SendTheMessagesToOtherPartitionsSoon();
    }

    async ValueTask SaveTheEpochOfThisActivationIfThereAreNewReplicas(IReadOnlyList<VariablesDescribedByTheirOwner> newReplicas)
    {
        if (newReplicas.Count > 0)
        {
            await _crossGrainOrders.SaveTheEpochOfThisActivation();
        }
    }

    async ValueTask SaveTheEpochOfThisActivationIfItTalksToOtherPartitions()
    {
        if (_savedSpace.State.TalksToOtherPartitions)
        {
            await _crossGrainOrders.SaveTheEpochOfThisActivation();
        }
    }
}
