using Microsoft.Extensions.Logging;
using SignalStore.Engine.Spaces.Effects.Dtos;
using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Spaces.Effects.AsynchronousRuns;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Effects.RunsInTheSpace;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Partitions.Abstractions;
using SignalStore.Engine.Spaces.Tree.Abstractions;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Tools;
using SignalStore.Engine.Tools.Helpers;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class EffectRuns(
    SpaceSignalModel space,
    ISpaceTreeChangesOfEffects tree,
    IVariablesOfOtherPartitions otherPartitions,
    EffectScriptCompiler compiler,
    SpaceFunctionCatalogInUse functions,
    TimeProvider timeProvider,
    SpaceValuesSaveSchedule saveSchedule,
    ILogger logger,
    Action whenTheAsynchronousRunsInFlightChange,
    Action<EffectVariableFollower> whenAnAsynchronousRunEnds)
{
    readonly List<AsynchronousEffectRunHeldUntilTheTreeChangeEnds> _runsHeldUntilTheTreeChangeEnds = [];
    readonly EffectAccessToTheSpace _access = new(space, tree, otherPartitions, saveSchedule, timeProvider);
    int _asynchronousRunsInFlight;
    int _treeChangesInProgress;

    public bool HasAsynchronousRunsInFlight => _asynchronousRunsInFlight > 0;

    public AsynchronousEffectRunsHeldWhileTheTreeChanges HoldTheAsynchronousRunsWhileTheTreeChanges()
    {
        _treeChangesInProgress++;
        return new AsynchronousEffectRunsHeldWhileTheTreeChanges(this);
    }

    public void StartTheHeldAsynchronousRunsIfTheTreeChangeEnded()
    {
        if (--_treeChangesInProgress > 0 || _runsHeldUntilTheTreeChangeEnds.Count == 0)
        {
            return;
        }

        var heldRuns = _runsHeldUntilTheTreeChangeEnds.ToArray();
        _runsHeldUntilTheTreeChangeEnds.Clear();
        foreach (var held in heldRuns)
        {
            RunAsynchronouslyLoggingAFailureOfTheMachine(held.Follower, held.Run, held.DependencyValues, held.Now);
        }
    }

    public void Run(EffectVariableFollower follower, EffectBaselineDependencyValues dependencyValues)
    {
        var now = timeProvider.GetUtcNow();
        try
        {
            switch (follower.EffectVariable.Script.Value)
            {
                case EffectScriptForItsInputTypes inline:
                    RunTheInlineScript(follower, inline, dependencyValues, now);
                    break;
                case BoundEffectFunctionBody body:
                    RunTheFunctionBody(follower, body, dependencyValues, now);
                    break;
            }
        }
        catch (Exception failure) when (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
        {
            follower.EffectVariable.RecordAFailedRunWith(dependencyValues, failure.ToScriptRejection().Message);
        }
    }

    public IReadOnlyList<VariablePath> PathsCheckedByTheScriptOf(EffectVariableFollower follower)
    {
        using (Signal.UntrackedScope())
        {
            try
            {
                return follower.EffectVariable.Script.Value switch
                {
                    EffectScriptForItsInputTypes inline => inline.CompilationForTheCurrentInputTypes(space, compiler, functions.Catalog.Signatures).Facts.CheckedPaths,
                    BoundEffectFunctionBody body => body.CallPreparedFor(functions.Catalog).CheckedPaths,
                    _ => []
                };
            }
            catch (Exception failure) when (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
            {
                logger.LogDebug(failure, "The script of {EffectPath} does not compile, so it checks no path until its run records the failure.", follower.Variable.Path);
                return [];
            }
        }
    }

    void RunTheInlineScript(EffectVariableFollower follower, EffectScriptForItsInputTypes inline, EffectBaselineDependencyValues dependencyValues, DateTimeOffset now)
    {
        var compilation = inline.CompilationForTheCurrentInputTypes(space, compiler, functions.Catalog.Signatures);
        if (compilation.IsAsync)
        {
            StartAnAsynchronousRun(follower, new InlineEffectScriptRunHeldUntilItEnds(inline.RetainTheCurrentCompilation(), functions.RetainTheCatalog()), dependencyValues, now);
            return;
        }

        var running = compilation.Run(space.ScriptValuesOf(follower.EffectVariable.InputPaths), ScriptTimeAt(now), functions.Catalog, new SynchronousEffectRunInTheSpace(follower, _access, now));
        CompleteTheRun(follower, running.ResultOfASynchronousRun(), dependencyValues, now);
    }

    void RunTheFunctionBody(EffectVariableFollower follower, BoundEffectFunctionBody body, EffectBaselineDependencyValues dependencyValues, DateTimeOffset now)
    {
        var call = body.CallPreparedFor(functions.Catalog);
        body.RejectNamespaceVariablesOfAnotherType(path => space.FindVariableUsedByScripts(path)!.ValueType);
        var writes = follower.EffectVariable.Paths.Writes;
        if (call.IsAsync)
        {
            StartAnAsynchronousRun(follower, new EffectFunctionBodyRunHeldUntilItEnds(call, body.NamespacePath, writes, functions.RetainTheCatalog()), dependencyValues, now);
            return;
        }

        var running = call.Run(space.ScriptValuesOf(follower.EffectVariable.InputPaths), body.NamespacePath, writes, ScriptTimeAt(now), new SynchronousEffectRunInTheSpace(follower, _access, now));
        CompleteTheRun(follower, running.ResultOfASynchronousRun(), dependencyValues, now);
    }

    void StartAnAsynchronousRun(EffectVariableFollower follower, IEffectScriptRunHeldUntilItEnds run, EffectBaselineDependencyValues dependencyValues, DateTimeOffset now)
    {
        follower.StartAnAsynchronousRun();
        _asynchronousRunsInFlight++;
        whenTheAsynchronousRunsInFlightChange();
        if (_treeChangesInProgress > 0)
        {
            _runsHeldUntilTheTreeChangeEnds.Add(new AsynchronousEffectRunHeldUntilTheTreeChangeEnds(follower, run, dependencyValues, now));
            return;
        }

        RunAsynchronouslyLoggingAFailureOfTheMachine(follower, run, dependencyValues, now);
    }

    void RunAsynchronouslyLoggingAFailureOfTheMachine(EffectVariableFollower follower, IEffectScriptRunHeldUntilItEnds run, EffectBaselineDependencyValues dependencyValues, DateTimeOffset now) =>
        _ = RunAsynchronously(follower, run, dependencyValues, now).LogIfItFails(logger, "An asynchronous effect run failed for a reason outside its script.");

    async Task RunAsynchronously(EffectVariableFollower follower, IEffectScriptRunHeldUntilItEnds run, EffectBaselineDependencyValues dependencyValues, DateTimeOffset now)
    {
        using var runHeldUntilItEnds = run;
        try
        {
            if (follower.IsStopped)
            {
                return;
            }

            var writes = await run.Run(space.ScriptValuesOf(follower.EffectVariable.InputPaths), ScriptTimeAt(now), new AsynchronousEffectRunInTheSpace(follower, _access, now));
            await CompleteTheAsynchronousRunUnlessStopped(follower, writes, dependencyValues);
        }
        catch (Exception failure) when (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
        {
            RecordTheFailureUnlessStopped(follower, dependencyValues, failure);
        }
        finally
        {
            EndTheAsynchronousRun(follower);
        }
    }

    async Task CompleteTheAsynchronousRunUnlessStopped(EffectVariableFollower follower, StagedVariableWrites writes, EffectBaselineDependencyValues dependencyValues)
    {
        if (follower.IsStopped)
        {
            return;
        }

        CompleteTheRun(follower, writes, dependencyValues, timeProvider.GetUtcNow());
        await saveSchedule.SaveTheValuesIfThePolicyAsksForIt();
    }

    static void RecordTheFailureUnlessStopped(EffectVariableFollower follower, EffectBaselineDependencyValues dependencyValues, Exception failure)
    {
        if (!follower.IsStopped)
        {
            follower.EffectVariable.RecordAFailedRunWith(dependencyValues, failure.ToScriptRejection().Message);
        }
    }

    void EndTheAsynchronousRun(EffectVariableFollower follower)
    {
        follower.FollowTheChanges();
        _asynchronousRunsInFlight--;
        whenAnAsynchronousRunEnds(follower);
    }

    void CompleteTheRun(EffectVariableFollower follower, StagedVariableWrites writes, EffectBaselineDependencyValues dependencyValues, DateTimeOffset completedAt)
    {
        _access.ApplyTheWrites(writes, completedAt);
        follower.EffectVariable.RecordASuccessfulRunWith(dependencyValues);
        follower.Variable.RecordAnEffectRunAt(completedAt);
        saveSchedule.MarkStale(follower.Variable.Path);
    }

    static ScriptTime ScriptTimeAt(DateTimeOffset now) => new StatelessScriptTime(now, new EarliestDueInstant());
}
