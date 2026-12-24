using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Context.Abstractions;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Compilation.Actions;

public sealed class ActionScriptCompilation : IDisposable
{
    readonly IDisposable _compiledCode;
    readonly Func<SpaceScriptContext, bool> _allowsTheInvocation;
    readonly Func<SpaceActionScriptContext, ValueTask> _run;
    readonly ActionScriptCompilationRequest _request;
    readonly int[] _inputIndexesBySchemaSlot;
    readonly int[] _writeIndexesBySchemaSlot;
    int _isDisposed;

    internal ActionScriptCompilation(IDisposable compiledCode, Func<SpaceScriptContext, bool> allowsTheInvocation, Func<SpaceActionScriptContext, ValueTask> run, ActionScriptCompilationRequest request)
    {
        _compiledCode = compiledCode;
        _allowsTheInvocation = allowsTheInvocation;
        _run = run;
        _request = request;
        _inputIndexesBySchemaSlot = request.InputIndexesBySchemaSlot();
        _writeIndexesBySchemaSlot = request.WriteIndexesBySchemaSlot();
    }

    public ActionScriptCompilationRequest Request => _request;

    public bool AllowsTheInvocation(IReadOnlyList<object?> inputValues, ScriptTime time, CompiledSpaceFunctionCatalog functions) =>
        _allowsTheInvocation(new SpaceScriptContext(inputValues, _inputIndexesBySchemaSlot, time, functions));

    public async ValueTask<StagedVariableWrites> Run(IReadOnlyList<object?> inputValues, ScriptTime time, CompiledSpaceFunctionCatalog functions, IActionRunInTheSpace runInTheSpace)
    {
        var stagedWrites = new StagedVariableWrites(_request.Action.Writes);
        var platform = new ActionPlatform(stagedWrites, runInTheSpace);
        await _run(new SpaceActionScriptContext(inputValues, _inputIndexesBySchemaSlot, _writeIndexesBySchemaSlot, time, functions, stagedWrites, platform));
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
