using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation;

public sealed class ComputedScriptCompilation : IDisposable
{
    readonly ReferenceCountedDisposable _compiledCode;
    readonly Func<SpaceScriptContext, object?, object?> _evaluate;
    readonly int[] _inputIndexesBySchemaSlot;
    int _isDisposed;

    internal ComputedScriptCompilation(ReferenceCountedDisposable compiledCode, Func<SpaceScriptContext, object?, object?> evaluate, int[] inputIndexesBySchemaSlot, ComputedScriptFacts facts)
    {
        _compiledCode = compiledCode;
        _evaluate = evaluate;
        _inputIndexesBySchemaSlot = inputIndexesBySchemaSlot;
        Facts = facts;
    }

    public ComputedScriptFacts Facts { get; }

    public bool IsReleased => Volatile.Read(ref _isDisposed) == 1;

    public object? Evaluate(IReadOnlyList<object?> inputValues, object previous, ScriptTime time, CompiledSpaceFunctionCatalog functions) =>
        _evaluate(new SpaceScriptContext(inputValues, _inputIndexesBySchemaSlot, time, functions), previous);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            _compiledCode.Release();
        }
    }
}
