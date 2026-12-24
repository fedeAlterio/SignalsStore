using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;

namespace SignalStore.Engine.Spaces.Effects.AsynchronousRuns;

public interface IEffectScriptRunHeldUntilItEnds : IDisposable
{
    ValueTask<StagedVariableWrites> Run(IReadOnlyList<object?> inputValues, ScriptTime time, IEffectRunInTheSpace runInTheSpace);
}
