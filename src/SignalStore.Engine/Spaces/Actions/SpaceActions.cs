using System.Collections.Immutable;
using SignalsDotnet;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Actions.Helpers;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Functions;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.ScriptChanges;
using SignalStore.Engine.Spaces.ValuesPersistence;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Actions;

public sealed class SpaceActions(
    IPersistentState<SpaceGrainState> savedSpace,
    SpaceSignalModel space,
    SavedSpaceWriter savedSpaceWriter,
    SpaceValuesSaveSchedule saveSchedule,
    TimeProvider timeProvider,
    ActionScriptCompiler compiler,
    ActionScriptPackages packages,
    SpaceFunctionCatalogInUse functions) : IDisposable
{
    readonly Dictionary<ActionName, ActionCompilationForItsRequest> _compilationsByAction = [];

    public IReadOnlyList<ActionDefinition> ActionsInNameOrder =>
        [.. ActionsByName.Values.OrderBy(static action => action.Name.Text, StringComparer.Ordinal)];

    public async ValueTask PrepareEverySavedActionFromItsPackageOrCompileIt(Guid spaceId, CancellationToken cancellationToken)
    {
        var requests = RequestsForTheActionsThatFollowTheRules(ActionsByName.Values, functions.Catalog.Signatures);
        var preparations = await packages.PrepareTheScriptsOfTheActivation(spaceId, requests, cancellationToken);
        for (var index = 0; index < requests.Count; index++)
        {
            ReplaceTheCompilationOf(requests[index].Action.Name, new ActionCompilationForItsRequest(requests[index], preparations[index]));
        }
    }

    public async ValueTask SetAction(ActionDefinition action, Guid spaceId)
    {
        space.RejectAnActionThatBreaksTheRulesOfTheSpace(action);
        using var compiledAction = CompileOrRejectWithTheReason(RequestFor(action, functions.Catalog.Signatures));
        var actionsAfterTheChange = ActionsByName.SetItem(action.Name, action);
        using var preparedActions = await PrepareTheActionsAgainstAChange(actionsAfterTheChange.Values, functions.Catalog.Signatures, spaceId);
        await SaveTheActions(actionsAfterTheChange);
        preparedActions.AdoptEveryScript();
    }

    public async ValueTask RemoveAction(ActionName name)
    {
        RejectAnActionThatDoesNotExist(name);
        await SaveTheActions(ActionsByName.Remove(name));
        if (_compilationsByAction.Remove(name, out var compilation))
        {
            compilation.Dispose();
        }
    }

    public async ValueTask<ActionOutcome[]> InvokeActions(IReadOnlyList<ActionInvocation> invocations)
    {
        var superseded = invocations.WhichAreSupersededByALaterInvocationOfTheSameCaller(ActionsByName);
        var outcomes = new ActionOutcome[invocations.Count];
        for (var index = 0; index < invocations.Count; index++)
        {
            outcomes[index] = superseded[index] ? ActionSuperseded.Instance : await InvokeTheAction(invocations[index]);
        }

        return outcomes;
    }

    public ValueTask<ScriptsPreparedAgainstAChange<ActionScriptCompilation>> PrepareEveryActionAgainst(SpaceFunctionSignatures newSignatures, Guid spaceId) =>
        PrepareTheActionsAgainstAChange(ActionsByName.Values, newSignatures, spaceId);

    public void RejectRemovingAVariableAnActionUses(IReadOnlyList<VariablePath> paths) =>
        ActionsByName.Values.RejectRemovingAVariableAnActionUses(paths);

    public void Dispose()
    {
        foreach (var compilation in _compilationsByAction.Values)
        {
            compilation.Dispose();
        }

        _compilationsByAction.Clear();
    }

    ImmutableDictionary<ActionName, ActionDefinition> ActionsByName => savedSpace.State.ActionsByName;

    async ValueTask<ActionOutcome> InvokeTheAction(ActionInvocation invocation)
    {
        if (!ActionsByName.TryGetValue(invocation.ActionName, out var action))
        {
            return ActionNotFound.Instance;
        }

        var run = new ActionRunInTheSpace(action, space, saveSchedule, timeProvider);
        try
        {
            return await RunTheAction(action, invocation.ArgumentsAsJson, run);
        }
        catch (Exception failure) when (!run.HasFailedToSave && failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
        {
            return new ActionFailed(failure.ToScriptRejection().Message);
        }
    }

    async ValueTask<ActionOutcome> RunTheAction(ActionDefinition action, IReadOnlyDictionary<string, string> argumentsAsJson, ActionRunInTheSpace run)
    {
        var arguments = action.ScriptValuesOfTheArguments(argumentsAsJson);
        var compilation = CompilationForTheCurrentVariables(action);
        object?[] inputValues = [.. arguments, .. space.ScriptValuesOf(compilation.Request.VariablePathsOfTheReadsThenTheWrites)];
        var time = new StatelessScriptTime(run.StartedAt, new EarliestDueInstant());
        if (!compilation.AllowsTheInvocation(inputValues, time, functions.Catalog))
        {
            return new ActionRejected(action.MessageWhenTheConditionRejects());
        }

        await run.ApplyTheLastWrites(await compilation.Run(inputValues, time, functions.Catalog, run));
        return new ActionApplied(run.ChangedPathsWithoutRepetitions);
    }

    ActionScriptCompilation CompilationForTheCurrentVariables(ActionDefinition action)
    {
        space.RejectAnActionThatBreaksTheRulesOfTheSpace(action);
        var request = RequestFor(action, functions.Catalog.Signatures);
        if (!_compilationsByAction.TryGetValue(action.Name, out var current) || current.Request != request)
        {
            current = new ActionCompilationForItsRequest(request, PrepareByCompiling(request));
            ReplaceTheCompilationOf(action.Name, current);
        }

        return current.Preparation.Value switch
        {
            PreparedScript<ActionScriptCompilation> prepared => prepared.Compilation.Value,
            ScriptThatDoesNotCompile rejected => throw new SignalStoreValidationException(MessageWhenTheActionDoesNotCompile(action.Name, rejected.Error)),
            _ => throw new InvalidOperationException("An action preparation holds one of its cases.")
        };
    }

    ScriptPreparation<ActionScriptCompilation> PrepareByCompiling(ActionScriptCompilationRequest request)
    {
        try
        {
            return new PreparedScript<ActionScriptCompilation>(compiler.Compile(request));
        }
        catch (SignalStoreValidationException rejection)
        {
            return new ScriptThatDoesNotCompile(rejection.Message);
        }
    }

    Lease<ActionScriptCompilation> CompileOrRejectWithTheReason(ActionScriptCompilationRequest request)
    {
        try
        {
            return compiler.Compile(request);
        }
        catch (SignalStoreValidationException rejection)
        {
            throw new SignalStoreValidationException(MessageWhenTheActionDoesNotCompile(request.Action.Name, rejection.Message));
        }
    }

    async ValueTask<ScriptsPreparedAgainstAChange<ActionScriptCompilation>> PrepareTheActionsAgainstAChange(IEnumerable<ActionDefinition> actions, SpaceFunctionSignatures signatures, Guid spaceId)
    {
        var signaturesBeforeTheChange = functions.Catalog.Signatures;
        var requests = RequestsForTheActionsThatFollowTheRules(actions, signatures);
        var preparations = await packages.PrepareTheScriptsOfAChange(spaceId, requests, CancellationToken.None);
        return new ScriptsPreparedAgainstAChange<ActionScriptCompilation>(
            [.. requests.Select((request, index) => new ScriptPreparedAgainstAChange<ActionScriptCompilation>(
                request.Action.Name.ToString(),
                preparations[index],
                () => packages.CompilesWithoutError(request with { FunctionSignatures = signaturesBeforeTheChange }),
                preparation => ReplaceTheCompilationOf(request.Action.Name, new ActionCompilationForItsRequest(request, preparation))))]);
    }

    List<ActionScriptCompilationRequest> RequestsForTheActionsThatFollowTheRules(IEnumerable<ActionDefinition> actions, SpaceFunctionSignatures signatures) =>
        [.. actions.Where(space.AllowsTheAction).Select(action => RequestFor(action, signatures))];

    ActionScriptCompilationRequest RequestFor(ActionDefinition action, SpaceFunctionSignatures signatures) =>
        new(action, space.ScriptValueTypesOf([.. action.Reads, .. action.Writes]), signatures);

    void ReplaceTheCompilationOf(ActionName name, ActionCompilationForItsRequest compilation)
    {
        if (_compilationsByAction.Remove(name, out var previous))
        {
            previous.Dispose();
        }

        _compilationsByAction[name] = compilation;
    }

    void RejectAnActionThatDoesNotExist(ActionName name)
    {
        if (!ActionsByName.ContainsKey(name))
        {
            throw new SignalStoreValidationException($"No action is named '{name}'.");
        }
    }

    ValueTask SaveTheActions(ImmutableDictionary<ActionName, ActionDefinition> actionsByName) =>
        savedSpaceWriter.ReplaceAPartOfTheSavedSpaceAndSaveIt(static state => state.ActionsByName, static (state, actions) => state with { ActionsByName = actions }, actionsByName);

    static string MessageWhenTheActionDoesNotCompile(ActionName name, string reason) =>
        $"The action '{name}' does not compile: {reason}";
}
