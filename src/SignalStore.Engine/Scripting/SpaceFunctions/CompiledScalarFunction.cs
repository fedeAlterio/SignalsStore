using SignalStore.Engine.Scripting.Context;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed record CompiledScalarFunction(Func<SpaceScriptContext, object?> Invoke, int[] ArgumentIndexesBySchemaSlot, SpaceFunctionFacts FactsIncludingTheFunctionsItCalls);
