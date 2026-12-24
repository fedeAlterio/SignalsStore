using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Compilation.Effects;

public sealed class EffectScriptCompilation : IDisposable
{
    readonly IDisposable _compiledCode;
    readonly Func<SpaceEffectScriptContext, ValueTask> _run;
    readonly EffectScriptCompilationRequest _request;
    readonly int[] _inputIndexesBySchemaSlot;
    readonly int[] _writeIndexesBySchemaSlot;
    int _isDisposed;

    internal EffectScriptCompilation(IDisposable compiledCode, Func<SpaceEffectScriptContext, ValueTask> run, EffectScriptCompilationRequest request, EffectScriptFacts facts)
    {
        _compiledCode = compiledCode;
        _run = run;
        _request = request;
        _inputIndexesBySchemaSlot = [.. Enumerable.Range(0, request.InputPaths.Count)];
        _writeIndexesBySchemaSlot = request.WriteIndexesBySchemaSlot();
        Facts = facts;
    }

    public EffectScriptFacts Facts { get; }

    public bool IsAsync => Facts.IsAsync;

    public async ValueTask<StagedVariableWrites> Run(IReadOnlyList<object?> inputValues, ScriptTime time, CompiledSpaceFunctionCatalog functions, IEffectRunInTheSpace runInTheSpace)
    {
        var stagedWrites = new StagedVariableWrites(_request.Writes);
        var platform = new EffectPlatform(stagedWrites, runInTheSpace);
        await _run(new SpaceEffectScriptContext(inputValues, _inputIndexesBySchemaSlot, _writeIndexesBySchemaSlot, time, functions, stagedWrites, platform));
        return stagedWrites;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
        {
            _compiledCode.Dispose();
        }
    }
}
