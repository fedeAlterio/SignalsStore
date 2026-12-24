using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Context.FunctionBodies;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed record CompiledEffectBody(
    EffectBodyFunctionDefinition Definition,
    Func<EffectFunctionBodyScriptContext, object?> Invoke,
    int[] ValueIndexesBySchemaSlot,
    int[] WriteIndexesBySchemaSlot,
    EffectScriptFacts Facts)
{
    public bool IsAsync => Facts.IsAsync;
}
