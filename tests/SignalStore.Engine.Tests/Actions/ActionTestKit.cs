using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Actions;

namespace SignalStore.Engine.Tests.Actions;

public static class ActionTestKit
{
    public static ActionParameter Parameter(string name, ActionParameterType type) => new(ActionParameterName.ParseOrThrow(name), type);

    public static ActionDefinition NewAction(
        string name,
        string source,
        IReadOnlyList<VariablePath> writes,
        IReadOnlyList<VariablePath>? reads = null,
        IReadOnlyList<ActionParameter>? parameters = null,
        ActionGuard? guard = null,
        ActionCoalescing? coalescing = null) =>
        ActionDefinition.Create(
            ActionName.ParseOrThrow(name),
            parameters ?? [],
            reads ?? [],
            writes,
            guard ?? UnguardedAction.Instance,
            coalescing ?? EveryInvocationRuns.Instance,
            source);

    public static ActionInvocation Invocation(string name, IReadOnlyDictionary<string, string>? argumentsAsJson = null, string callerKey = "") =>
        new(ActionName.ParseOrThrow(name), argumentsAsJson ?? new Dictionary<string, string>(), callerKey);
}
