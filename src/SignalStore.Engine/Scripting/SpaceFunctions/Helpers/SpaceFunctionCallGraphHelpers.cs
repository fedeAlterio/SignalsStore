using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;

namespace SignalStore.Engine.Scripting.SpaceFunctions.Helpers;

public static class SpaceFunctionCallGraphHelpers
{
    extension(IReadOnlyDictionary<string, ComputedScriptFacts> directFactsByName)
    {
        public void RejectFunctionsThatCallThemselves()
        {
            var finished = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in directFactsByName.Keys.Order(StringComparer.Ordinal))
            {
                directFactsByName.RejectACallLoopReachableFrom(name, [], finished);
            }
        }

        public SpaceFunctionFacts FactsOf(string name)
        {
            var usesTime = false;
            var readsTheClockOrRandomness = false;
            var temporalSlotKeys = new List<string>();
            foreach (var facts in directFactsByName.FactsOfTheFunctionAndOfEveryFunctionItReaches(name))
            {
                usesTime |= facts.UsesTime;
                readsTheClockOrRandomness |= facts.ReadsPreviousValueClockOrRandomness;
                temporalSlotKeys.AddRange(facts.TemporalSlotKeys);
            }

            return new SpaceFunctionFacts(usesTime, readsTheClockOrRandomness, [.. temporalSlotKeys.Distinct(StringComparer.Ordinal)]);
        }

        void RejectACallLoopReachableFrom(string name, List<string> callPath, HashSet<string> finished)
        {
            if (callPath.IndexOf(name) is var loopStart and >= 0)
            {
                throw new SignalStoreValidationException($"The function '{callPath[loopStart]}' calls itself, through {string.Join(", ", callPath.Skip(loopStart + 1).Append(name))}.");
            }

            if (finished.Contains(name))
            {
                return;
            }

            callPath.Add(name);
            foreach (var called in directFactsByName[name].CalledFunctions)
            {
                directFactsByName.RejectACallLoopReachableFrom(called, callPath, finished);
            }

            callPath.RemoveAt(callPath.Count - 1);
            finished.Add(name);
        }

        IEnumerable<ComputedScriptFacts> FactsOfTheFunctionAndOfEveryFunctionItReaches(string name)
        {
            var reached = new HashSet<string>(StringComparer.Ordinal);
            var pending = new Stack<string>([name]);
            while (pending.TryPop(out var next))
            {
                if (!reached.Add(next))
                {
                    continue;
                }

                var facts = directFactsByName[next];
                yield return facts;
                foreach (var called in facts.CalledFunctions)
                {
                    pending.Push(called);
                }
            }
        }
    }
}
