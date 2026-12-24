using Microsoft.Extensions.Logging;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Spaces.Effects.AsynchronousRuns;
using SignalStore.Engine.Spaces.Effects.Dtos;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Effects.Pacing;
using SignalStore.Engine.Spaces.Effects.Pacing.Helpers;
using SignalStore.Engine.Spaces.Existence.Helpers;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.Tree.Abstractions;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Spaces.WakeUp;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class SpaceEffectVariables : IDisposable
{
    readonly SpaceSignalModel _space;
    readonly TimeProvider _timeProvider;
    readonly SpaceValuesSaveSchedule _saveSchedule;
    readonly SpaceWakeUpReasonSwitch _effectsWaitingToRun;
    readonly Dictionary<VariablePath, EffectVariableFollower> _followersByPath = new();
    readonly DueInstantsByKey<VariablePath> _pacingDeadlinesByEffectPath;
    readonly SpaceFunctionCatalogInUse _functions;
    readonly EffectRuns _runs;
    readonly IVariablesOfOtherPartitions _otherPartitions;

    public SpaceEffectVariables(IGrainBase grain, SpaceSignalModel space, ISpaceTreeChangesOfEffects tree, IVariablesOfOtherPartitions otherPartitions, EffectScriptCompiler compiler, SpaceFunctionCatalogInUse functions, TimeProvider timeProvider, SpaceValuesSaveSchedule saveSchedule, SpaceWakeUpReasonSwitch effectsWaitingToRun, ILogger logger)
    {
        _space = space;
        _timeProvider = timeProvider;
        _saveSchedule = saveSchedule;
        _effectsWaitingToRun = effectsWaitingToRun;
        _functions = functions;
        _otherPartitions = otherPartitions;
        _pacingDeadlinesByEffectPath = new DueInstantsByKey<VariablePath>(grain, timeProvider, RunOrRescheduleTheEffectsWhoseDeadlineIsReached);
        _runs = new EffectRuns(space, tree, otherPartitions, compiler, functions, timeProvider, saveSchedule, logger, TellWhetherSomeEffectIsWaitingToRun, FollowTheChangesMissedDuringTheAsynchronousRun);
    }

    public void StartFollowingTheDependenciesOfEveryEffect(IEnumerable<SpaceVariableSignalModel> variables)
    {
        foreach (var variable in variables)
        {
            if (variable.Kind.Value is EffectSpaceVariable effect)
            {
                EffectVariableFollower.RegisterThenStartFollowing(variable, effect, RegisterTheFollower, RunTheEffectIfItsDependenciesChanged);
            }
        }

        TellWhetherSomeEffectIsWaitingToRun();
    }

    public IReadOnlySet<VariablePath> PathsCheckedByEveryEffect() => _followersByPath.Values.SelectMany(_runs.PathsCheckedByTheScriptOf).ToHashSet();

    public AsynchronousEffectRunsHeldWhileTheTreeChanges HoldTheAsynchronousRunsWhileTheTreeChanges() => _runs.HoldTheAsynchronousRunsWhileTheTreeChanges();

    public void StopFollowingTheDependenciesOf(VariablePath path)
    {
        _pacingDeadlinesByEffectPath.Cancel(path);
        if (_followersByPath.Remove(path, out var follower))
        {
            follower.Dispose();
        }

        TellWhetherSomeEffectIsWaitingToRun();
    }

    public void Dispose()
    {
        _pacingDeadlinesByEffectPath.Dispose();
        foreach (var follower in _followersByPath.Values)
        {
            follower.Dispose();
        }

        _followersByPath.Clear();
    }

    void RunTheEffectIfItsDependenciesChanged(EffectVariableFollower follower)
    {
        if (!TryReadTheDependencyValuesOf(follower, out var dependencyValues) || follower.IsRunningAsynchronously)
        {
            return;
        }

        using (Signal.UntrackedScope())
        {
            if (follower.EffectVariable.TryAlignTheBaselineToThePathsCheckedIn(dependencyValues))
            {
                _saveSchedule.MarkStale(follower.Variable.Path);
            }

            var isPending = follower.EffectVariable.IsPendingWith(dependencyValues);
            if (follower.IsWaitingForItsFirstValues && follower.EffectVariable.Deadline.Value is PacingDeadlineAt savedDeadline)
            {
                ResumeTheSavedDeadline(follower, savedDeadline, isPending);
                return;
            }

            follower.FollowTheChanges();
            FollowThePacingDecision(follower.EffectVariable.Definition.Pacing.WhenTheDependenciesChange(follower.EffectVariable.Deadline, isPending, _timeProvider.GetUtcNow()), follower, dependencyValues);
        }
    }

    void RegisterTheFollower(EffectVariableFollower follower) => _followersByPath[follower.Variable.Path] = follower;

    bool TryReadTheDependencyValuesOf(EffectVariableFollower follower, out EffectBaselineDependencyValues dependencyValues)
    {
        if (follower.EffectVariable.Script.Value is BoundEffectFunctionBody)
        {
            _functions.FollowTheChangesOfTheCatalog();
        }

        dependencyValues = new EffectBaselineDependencyValues(_space.ReadTheValuesOf(follower.EffectVariable.Paths.DependsOn));
        var checkedPaths = _runs.PathsCheckedByTheScriptOf(follower);
        if (checkedPaths.Count == 0)
        {
            return true;
        }

        var isEveryExistenceKnown = _otherPartitions.TryReadTheExistenceOfEachCheckedPath(checkedPaths, out var existence);
        dependencyValues = dependencyValues with { ExistenceOfTheCheckedPaths = existence };
        return isEveryExistenceKnown;
    }

    void FollowTheChangesMissedDuringTheAsynchronousRun(EffectVariableFollower follower)
    {
        if (!follower.IsStopped)
        {
            RunTheEffectIfItsDependenciesChanged(follower);
        }

        TellWhetherSomeEffectIsWaitingToRun();
    }

    void ResumeTheSavedDeadline(EffectVariableFollower follower, PacingDeadlineAt savedDeadline, bool isPending)
    {
        if (isPending)
        {
            follower.ResumeAMissedRunAtTheDeadline();
        }
        else
        {
            follower.FollowTheChanges();
        }

        _pacingDeadlinesByEffectPath.Schedule(follower.Variable.Path, savedDeadline.Instant);
        TellWhetherSomeEffectIsWaitingToRun();
    }

    async Task RunOrRescheduleTheEffectsWhoseDeadlineIsReached(IReadOnlyList<ReachedDueInstant<VariablePath>> reachedDeadlines)
    {
        foreach (var (path, _) in reachedDeadlines)
        {
            if (_followersByPath.TryGetValue(path, out var follower))
            {
                RunOrRescheduleAtTheReachedDeadline(follower);
            }
        }

        TellWhetherSomeEffectIsWaitingToRun();
        await _saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
    }

    void RunOrRescheduleAtTheReachedDeadline(EffectVariableFollower follower)
    {
        if (!TryReadTheDependencyValuesOf(follower, out var dependencyValues))
        {
            ReplaceTheDeadline(follower, NoPacingDeadline.Instance);
            follower.FollowTheChanges();
            return;
        }

        if (follower.IsRunningAsynchronously)
        {
            ReplaceTheDeadline(follower, NoPacingDeadline.Instance);
            return;
        }

        var isPending = follower.EffectVariable.IsPendingWith(dependencyValues);
        var pacing = follower.EffectVariable.Definition.Pacing;
        var now = _timeProvider.GetUtcNow();
        var decision = follower.IsResumingAMissedRunAtTheDeadline
            ? pacing.WhenTheDeadlineOfAMissedRunIsReached(isPending, now)
            : pacing.WhenTheDeadlineIsReached(isPending, now);
        follower.FollowTheChanges();
        FollowThePacingDecision(decision, follower, dependencyValues);
    }

    void FollowThePacingDecision(EffectPacingDecision decision, EffectVariableFollower follower, EffectBaselineDependencyValues dependencyValues)
    {
        ReplaceTheDeadline(follower, decision.Deadline);
        if (decision.RunsNow)
        {
            _runs.Run(follower, dependencyValues);
        }
    }

    void ReplaceTheDeadline(EffectVariableFollower follower, PacingDeadline deadline)
    {
        if (!follower.EffectVariable.ReplaceTheDeadlineIfItDiffers(deadline))
        {
            return;
        }

        if (deadline.Value is PacingDeadlineAt at)
        {
            _pacingDeadlinesByEffectPath.Schedule(follower.Variable.Path, at.Instant);
        }
        else
        {
            _pacingDeadlinesByEffectPath.Cancel(follower.Variable.Path);
        }

        _saveSchedule.MarkStale(follower.Variable.Path);
        TellWhetherSomeEffectIsWaitingToRun();
    }

    void TellWhetherSomeEffectIsWaitingToRun() =>
        _effectsWaitingToRun.KeepTheSpaceAwakeWhile(_runs.HasAsynchronousRunsInFlight || _pacingDeadlinesByEffectPath.HasAny);
}
