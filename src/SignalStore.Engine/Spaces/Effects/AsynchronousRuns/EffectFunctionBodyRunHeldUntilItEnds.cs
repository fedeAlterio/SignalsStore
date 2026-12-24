using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Effects.AsynchronousRuns;

public sealed class EffectFunctionBodyRunHeldUntilItEnds(
    PreparedEffectBodyCall call,
    VariablePath namespacePath,
    IReadOnlyList<VariablePath> writes,
    Lease<CompiledSpaceFunctionCatalog>? catalogOfTheCall) : IEffectScriptRunHeldUntilItEnds
{
    public ValueTask<StagedVariableWrites> Run(IReadOnlyList<object?> inputValues, ScriptTime time, IEffectRunInTheSpace runInTheSpace) =>
        call.Run(inputValues, namespacePath, writes, time, runInTheSpace);

    public void Dispose() => catalogOfTheCall?.Dispose();
}
