using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Effects.AsynchronousRuns;

public sealed class InlineEffectScriptRunHeldUntilItEnds(Lease<EffectScriptCompilation> compilation, Lease<CompiledSpaceFunctionCatalog>? functions) : IEffectScriptRunHeldUntilItEnds
{
    public ValueTask<StagedVariableWrites> Run(IReadOnlyList<object?> inputValues, ScriptTime time, IEffectRunInTheSpace runInTheSpace) =>
        compilation.Value.Run(inputValues, time, functions?.Value ?? CompiledSpaceFunctionCatalog.Empty, runInTheSpace);

    public void Dispose()
    {
        compilation.Dispose();
        functions?.Dispose();
    }
}
