using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ScriptChanges;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Computed;

public sealed class SpaceComputedVariables : IDisposable
{
    readonly SpaceSignalModel _space;
    readonly ComputedScriptCompiler _compiler;
    readonly ComputedScriptPackages _packages;
    readonly SpaceFunctionCatalogInUse _functions;
    readonly TimeProvider _timeProvider;
    readonly Action<VariablePath> _markTheSavedStateStale;
    readonly Func<ValueTask> _saveTheValuesIfThePolicyAsksForIt;
    readonly Dictionary<VariablePath, FollowedComputedVariable> _followedComputedByPath = new();
    readonly DueInstantsByKey<VariablePath> _dueInstantsByComputedPath;

    public SpaceComputedVariables(IGrainBase grain, SpaceSignalModel space, ComputedScriptCompiler compiler, ComputedScriptPackages packages, SpaceFunctionCatalogInUse functions, TimeProvider timeProvider, Action<VariablePath> markTheSavedStateStale, Func<ValueTask> saveTheValuesIfThePolicyAsksForIt)
    {
        _space = space;
        _compiler = compiler;
        _packages = packages;
        _functions = functions;
        _timeProvider = timeProvider;
        _markTheSavedStateStale = markTheSavedStateStale;
        _saveTheValuesIfThePolicyAsksForIt = saveTheValuesIfThePolicyAsksForIt;
        _dueInstantsByComputedPath = new DueInstantsByKey<VariablePath>(grain, timeProvider, RecomputeTheComputedWhoseDueInstantIsReached);
    }

    public async ValueTask PrepareEveryComputedFromItsPackagesOrCompileIt(Guid spaceId, CancellationToken cancellationToken)
    {
        var computedWithTheirRequests = EveryInlineComputedWithItsPathAndCompilationRequest(_functions.Catalog.Signatures);
        var preparations = await _packages.PrepareTheScriptsOfTheActivation(spaceId, [.. computedWithTheirRequests.Select(static entry => entry.Request)], cancellationToken);
        for (var index = 0; index < computedWithTheirRequests.Count; index++)
        {
            computedWithTheirRequests[index].Script.AdoptThePreparedScript(computedWithTheirRequests[index].Request, preparations[index], _functions.Catalog);
        }
    }

    public async ValueTask<ScriptsPreparedAgainstAChange<ComputedScriptCompilation>> PrepareEveryComputedAgainst(SpaceFunctionSignatures signatures, CompiledSpaceFunctionCatalog catalog, Guid spaceId, CancellationToken cancellationToken)
    {
        var signaturesBeforeTheChange = _functions.Catalog.Signatures;
        var computedWithTheirRequests = EveryInlineComputedWithItsPathAndCompilationRequest(signatures);
        var preparations = await _packages.PrepareTheScriptsOfAChange(spaceId, [.. computedWithTheirRequests.Select(static entry => entry.Request)], cancellationToken);
        return new ScriptsPreparedAgainstAChange<ComputedScriptCompilation>(
            [.. computedWithTheirRequests.Select((entry, index) => new ScriptPreparedAgainstAChange<ComputedScriptCompilation>(
                entry.Path.ToString(),
                preparations[index],
                () => _packages.CompilesWithoutError(entry.Request with { FunctionSignatures = signaturesBeforeTheChange }),
                preparation => entry.Script.AdoptThePreparedScript(entry.Request, preparation, catalog)))]);
    }

    public async ValueTask PackageTheComputedNoPackageCoversYet(Guid spaceId, CancellationToken cancellationToken)
    {
        var preparations = await _packages.PrepareTheScriptsOfAChange(spaceId, [.. EveryInlineComputedWithItsPathAndCompilationRequest(_functions.Catalog.Signatures).Select(static entry => entry.Request)], cancellationToken);
        ScriptPreparationHelpers.ReleaseTheLeasesOf(preparations);
    }

    public Dictionary<VariablePath, FirstEvaluatedComputed> EvaluateTheComputedOfTheBatchForTheFirstTime(AddVariablesPlan plan, DateTimeOffset now) =>
        new FirstEvaluationOfTheComputedOfABatch(plan, _space, _compiler, _functions.Catalog).EvaluateEveryComputedAt(now);

    public void StartFollowingTheDependenciesOfEveryComputed(IEnumerable<SpaceVariableSignalModel> variables)
    {
        foreach (var variable in variables)
        {
            if (variable.Kind.Value is ComputedSpaceVariable computed)
            {
                _followedComputedByPath[variable.Path] = new FollowedComputedVariable(new Effect(() => RecomputeTheComputedVariable(variable, computed), EffectKind.Computation), computed);
            }
        }
    }

    public void StopFollowingTheDependenciesOf(VariablePath path)
    {
        _dueInstantsByComputedPath.Cancel(path);
        if (_followedComputedByPath.Remove(path, out var followed))
        {
            followed.Dispose();
        }
    }

    public void Dispose()
    {
        _dueInstantsByComputedPath.Dispose();
        foreach (var followed in _followedComputedByPath.Values)
        {
            followed.Dispose();
        }

        _followedComputedByPath.Clear();
    }

    async Task RecomputeTheComputedWhoseDueInstantIsReached(IReadOnlyList<ReachedDueInstant<VariablePath>> reachedDueInstants)
    {
        using (Signal.BatchScope())
        {
            foreach (var (path, dueInstant) in reachedDueInstants)
            {
                _followedComputedByPath[path].Computed.ReachedDueInstant.Post(dueInstant);
            }
        }

        await _saveTheValuesIfThePolicyAsksForIt();
    }

    void RecomputeTheComputedVariable(SpaceVariableSignalModel variable, ComputedSpaceVariable computed)
    {
        var reachedDueInstant = computed.ReachedDueInstant.TakeTrackingTheNextPosts();
        var inputs = new ComputedDependencyValuesReadOnDemand(_space, computed.DependsOn);
        try
        {
            var evaluation = computed.Script.Value switch
            {
                ComputedScriptForItsInputTypes inline => EvaluateTheInlineScript(variable, computed, inline, inputs, reachedDueInstant),
                BoundComputedFunctionBody body => EvaluateTheFunctionBody(variable, computed, body, inputs, reachedDueInstant),
                _ => throw new ArgumentOutOfRangeException(nameof(computed), computed.Script.Value, "A computed script must hold one of its cases.")
            };
            ApplyTheResult(variable, computed, evaluation, reachedDueInstant ?? EvaluationInstantFromTheDependenciesReadSoFar(variable, inputs));
            ScheduleTheNextDueInstantOrCancelIt(variable.Path, evaluation.NextDueInstant);
        }
        catch (Exception failure) when (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
        {
            computed.RecordAFailedEvaluation(failure.ToScriptRejection().Message);
            inputs.TrackEveryDependency();
            _functions.FollowTheChangesOfTheCatalog();
            _dueInstantsByComputedPath.Cancel(variable.Path);
        }
    }

    ComputedEvaluationResult EvaluateTheInlineScript(SpaceVariableSignalModel variable, ComputedSpaceVariable computed, ComputedScriptForItsInputTypes inline, ComputedDependencyValuesReadOnDemand inputs, DateTimeOffset? reachedDueInstant)
    {
        var functions = _functions.Catalog;
        var compiled = inline.CompilationMatching(inputs, _compiler, functions);
        TrackEveryDependencyIfTheResultCanChangeWithoutThem(compiled.FactsIncludingTheCalledFunctions.ResultCanChangeWithoutTheValuesItRead, inputs);
        FollowTheFunctionsIfItCallsAny(compiled.FactsIncludingTheCalledFunctions);
        return computed.EvaluateTheInlineScript(compiled.Compilation.Value, inputs, variable.ValueWithoutTrackingIt(), reachedDueInstant ?? EvaluationInstantFromTheDependenciesReadSoFar(variable, inputs), functions);
    }

    ComputedEvaluationResult EvaluateTheFunctionBody(SpaceVariableSignalModel variable, ComputedSpaceVariable computed, BoundComputedFunctionBody body, ComputedDependencyValuesReadOnDemand inputs, DateTimeOffset? reachedDueInstant)
    {
        _functions.FollowTheChangesOfTheCatalog();
        var call = body.CallPreparedFor(_functions.Catalog);
        body.RejectNamespaceVariablesOfAnotherType(computed.DependsOn, path => _space.FindVariableUsedByScripts(path)!.ValueType);
        TrackEveryDependencyIfTheResultCanChangeWithoutThem(call.Facts.ResultCanChangeWithoutTheValuesItRead, inputs);
        return computed.EvaluateTheFunctionBody(call, body.NamespacePath, inputs, reachedDueInstant ?? EvaluationInstantFromTheDependenciesReadSoFar(variable, inputs));
    }

    void FollowTheFunctionsIfItCallsAny(ComputedScriptFacts facts)
    {
        if (facts.CalledFunctions.Count > 0)
        {
            _functions.FollowTheChangesOfTheCatalog();
        }
    }

    static void TrackEveryDependencyIfTheResultCanChangeWithoutThem(bool resultCanChangeWithoutTheValuesItRead, ComputedDependencyValuesReadOnDemand inputs)
    {
        if (resultCanChangeWithoutTheValuesItRead)
        {
            inputs.TrackEveryDependency();
        }
    }

    DateTimeOffset EvaluationInstantFromTheDependenciesReadSoFar(SpaceVariableSignalModel variable, ComputedDependencyValuesReadOnDemand inputs) =>
        ComputedEvaluationInstantHelpers.EvaluationInstantOf(inputs.LatestChangeOfTheDependenciesRead, variable.ValueChangedAtWithoutTrackingIt(), _timeProvider.GetUtcNow());

    void ApplyTheResult(SpaceVariableSignalModel variable, ComputedSpaceVariable computed, ComputedEvaluationResult evaluation, DateTimeOffset at)
    {
        computed.RecordASuccessfulEvaluation();
        var valueChanged = variable.ReplaceTheValueIfItDiffers(evaluation.Value, at);
        if (valueChanged || evaluation.ChangedItsTemporalSlots)
        {
            _markTheSavedStateStale(variable.Path);
        }
    }

    void ScheduleTheNextDueInstantOrCancelIt(VariablePath path, DateTimeOffset? nextDueInstant)
    {
        if (nextDueInstant is { } dueInstant)
        {
            _dueInstantsByComputedPath.Schedule(path, dueInstant);
        }
        else
        {
            _dueInstantsByComputedPath.Cancel(path);
        }
    }

    List<(VariablePath Path, ComputedScriptForItsInputTypes Script, ComputedScriptCompilationRequest Request)> EveryInlineComputedWithItsPathAndCompilationRequest(SpaceFunctionSignatures signatures) =>
        [.. _space.ComputedWithEveryDependencyAndItsPath()
            .Where(static entry => entry.Computed.Script.Value is ComputedScriptForItsInputTypes)
            .Select(entry => (entry.Path, Script: (ComputedScriptForItsInputTypes)entry.Computed.Script.Value!, entry.Computed.DependsOn))
            .Select(entry => (entry.Path, entry.Script, Request: entry.Script.CompilationRequestFor(new ComputedDependencyValuesReadOnDemand(_space, entry.DependsOn).ReadTheInputTypes(), signatures)))];

    sealed record FollowedComputedVariable(Effect Effect, ComputedSpaceVariable Computed) : IDisposable
    {
        public void Dispose()
        {
            Effect.Dispose();
            Computed.Dispose();
        }
    }

}
