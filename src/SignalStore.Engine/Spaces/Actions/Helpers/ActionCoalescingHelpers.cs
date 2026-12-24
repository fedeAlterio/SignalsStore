using System.Collections.Immutable;
using SignalStore.Contracts.Actions;
using SignalStore.Engine.Contracts.Actions;

namespace SignalStore.Engine.Spaces.Actions.Helpers;

public static class ActionCoalescingHelpers
{
    public static bool[] WhichAreSupersededByALaterInvocationOfTheSameCaller(this IReadOnlyList<ActionInvocation> invocations, ImmutableDictionary<ActionName, ActionDefinition> actionsByName)
    {
        var latestIndexByCallerAndAction = new Dictionary<(string CallerKey, ActionName ActionName), int>();
        for (var index = 0; index < invocations.Count; index++)
        {
            if (actionsByName.TryGetValue(invocations[index].ActionName, out var action) && action.Coalescing.Value is LatestInvocationPerCaller)
            {
                latestIndexByCallerAndAction[(invocations[index].CallerKey, invocations[index].ActionName)] = index;
            }
        }

        var superseded = new bool[invocations.Count];
        foreach (var ((callerKey, actionName), latestIndex) in latestIndexByCallerAndAction)
        {
            for (var index = 0; index < latestIndex; index++)
            {
                superseded[index] |= invocations[index].CallerKey == callerKey && invocations[index].ActionName == actionName;
            }
        }

        return superseded;
    }
}
