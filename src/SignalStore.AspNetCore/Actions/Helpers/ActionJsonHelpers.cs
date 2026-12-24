using System.Text.Json;
using SignalStore.AspNetCore.Scripts.Helpers;
using SignalStore.Contracts.Actions;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.VariableNames;
using SignalStore.Engine.Scripting.VariableNames.Helpers;
using SignalStore.Engine.Spaces.Routing.Abstractions;
using SignalStore.HttpContracts.Actions.Dtos;

namespace SignalStore.AspNetCore.Actions.Helpers;

public static class ActionJsonHelpers
{
    public static async ValueTask<ActionDefinition> ReadTheActionWithWhatItsScriptUses(this ISignalStoreSpaces spaces, Guid spaceId, ActionName name, ActionDefinitionJson json)
    {
        ScriptSourceRules.RejectAnEmptyOrTooLongSource(json.Source, "An action");
        string[] sources = json.Guard is { } guard ? [json.Source, guard.Condition] : [json.Source];
        string[] rootsOfTheParameters = [.. (json.Parameters ?? []).SelectMany(static parameter => new[] { parameter.Name.Text, $"{NamesInScriptHelpers.RootOfEveryVariable}.{parameter.Name}" })];
        var variables = await VariablesNamedInScripts.FindInTheSpace(spaces, spaceId, sources, pathsAboutToExist: []);
        variables.RejectAnActionWithProblems(name, json, rootsOfTheParameters);
        return json.ToAction(name, variables.PathsUsedBy(rootsOfTheParameters, sources));
    }

    public static ActionJson ToJson(this ActionDefinition action) => new(action.Name, new ActionDefinitionJson(
        action.Source,
        [.. action.Parameters.Select(static parameter => new ActionParameterJson(parameter.Name, parameter.Type))],
        action.Guard.Value is GuardedAction guard ? new ActionGuardJson(guard.Condition, (guard.RejectionMessage.Value as CustomActionRejectionMessage)?.Text) : null,
        action.Coalescing.Value is LatestInvocationPerCaller ? ActionCoalescingJson.LatestInvocationPerCaller : ActionCoalescingJson.EveryInvocationRuns), action.Reads, action.Writes);

    public static ActionInvocation ToInvocation(this ActionInvocationJson json) =>
        new(json.Action, (json.Arguments ?? new Dictionary<string, JsonElement>()).ToDictionary(static argument => argument.Key, static argument => argument.Value.GetRawText()), json.Caller);

    public static ActionOutcomeJson ToJson(this ActionOutcome outcome) => outcome.Value switch
    {
        ActionApplied applied => new ActionAppliedJson(applied.Changed),
        ActionRejected rejected => new ActionRejectedJson(rejected.Message),
        ActionNotFound => new ActionNotFoundJson(),
        ActionSuperseded => new ActionSupersededJson(),
        ActionFailed failed => new ActionFailedJson(failed.Message),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome))
    };

    static void RejectAnActionWithProblems(this VariablesNamedInScripts variables, ActionName name, ActionDefinitionJson json, string[] rootsOfTheParameters)
    {
        var problemsOfTheSource = variables.ProblemsOf(json.Source, rootsOfTheParameters).Select(static problem => problem.Describe());
        var problemsOfTheCondition = json.Guard is { } guard
            ? variables.ProblemsOf(guard.Condition, rootsOfTheParameters).Select(static problem => problem.DescribeAsPartOf(ActionScriptCompiler.ConditionDeclarationName))
            : [];
        problemsOfTheSource.Concat(problemsOfTheCondition).RejectWhenThereIsAny($"The action '{name}' does not compile: ");
    }

    static ActionDefinition ToAction(this ActionDefinitionJson json, ActionName name, PathsUsedByAScript used) => ActionDefinition.Create(
        name,
        [.. (json.Parameters ?? []).Select(static parameter => new ActionParameter(parameter.Name, parameter.Type))],
        used.OnlyRead,
        used.Written,
        json.Guard.ToGuard(),
        json.Coalescing == ActionCoalescingJson.LatestInvocationPerCaller ? (ActionCoalescing)LatestInvocationPerCaller.Instance : EveryInvocationRuns.Instance,
        json.Source);

    static ActionGuard ToGuard(this ActionGuardJson? guard) => guard switch
    {
        null => UnguardedAction.Instance,
        { RejectionMessage: { } message } => GuardedAction.Create(guard.Condition, message),
        _ => GuardedAction.Create(guard.Condition)
    };
}
