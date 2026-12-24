using SignalStore.Engine.Scripting.Compilation;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class CalledFunctionFactsHelpers
{
    public static ComputedScriptFacts IncludingTheFunctionsItCalls(this ComputedScriptFacts facts, CompiledSpaceFunctionCatalog functions)
    {
        if (facts.CalledFunctions.Count == 0)
        {
            return facts;
        }

        var called = functions.FactsOfTheFunctionsCalled(facts.CalledFunctions);
        return facts with
        {
            UsesTime = facts.UsesTime || called.UsesTime,
            ReadsPreviousValueClockOrRandomness = facts.ReadsPreviousValueClockOrRandomness || called.ReadsTheClockOrRandomness,
            TemporalSlotKeys = [.. facts.TemporalSlotKeys.Union(called.TemporalSlotKeys, StringComparer.Ordinal)]
        };
    }
}
