using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.Context.FunctionBodies;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed record CompiledComputedBody(
    ComputedBodyFunctionDefinition Definition,
    Func<FunctionBodyScriptContext, object?> Invoke,
    int[] ValueIndexesBySchemaSlot,
    SpaceFunctionFacts FactsIncludingTheFunctionsItCalls);
