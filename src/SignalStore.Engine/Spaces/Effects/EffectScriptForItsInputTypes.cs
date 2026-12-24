using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Effects.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Effects;

public sealed class EffectScriptForItsInputTypes(InlineEffectScript script, IReadOnlyList<VariablePath> inputPaths) : IDisposable
{
    EffectScriptState _state = EffectScriptNotCompiledYet.Instance;

    public EffectScriptCompilation CompilationForTheCurrentInputTypes(SpaceSignalModel space, EffectScriptCompiler compiler, SpaceFunctionSignatures functionSignatures) => _state.Value switch
    {
        EffectScriptCompiledForInputTypes compiled when IsFor(compiled.Request, space, functionSignatures) => compiled.Compilation.Value,
        EffectScriptRejectedForInputTypes rejected when IsFor(rejected.Request, space, functionSignatures) => throw new SignalStoreValidationException(rejected.Error),
        _ => CompileForTheInputTypes(CompilationRequestFor(space.ScriptValueTypesOf(inputPaths), functionSignatures), compiler)
    };

    public Lease<EffectScriptCompilation> RetainTheCurrentCompilation() => _state.Value switch
    {
        EffectScriptCompiledForInputTypes compiled => compiled.Compilation.Retain(),
        _ => throw new InvalidOperationException("The effect script has no compilation to retain.")
    };

    public EffectScriptCompilationRequest CompilationRequestFor(IReadOnlyList<Type> inputTypes, SpaceFunctionSignatures functionSignatures) =>
        new(script.Source, inputPaths, inputTypes, script.Writes, functionSignatures);

    public void AdoptThePreparedScript(EffectScriptCompilationRequest request, ScriptPreparation<EffectScriptCompilation> preparation)
    {
        switch (preparation.Value)
        {
            case PreparedScript<EffectScriptCompilation> prepared:
                ReplaceTheState(new EffectScriptCompiledForInputTypes(request, prepared.Compilation));
                break;
            case ScriptThatDoesNotCompile rejected:
                ReplaceTheState(new EffectScriptRejectedForInputTypes(request, rejected.Error));
                break;
        }
    }

    public void Dispose() => ReplaceTheState(EffectScriptNotCompiledYet.Instance);

    EffectScriptCompilation CompileForTheInputTypes(EffectScriptCompilationRequest request, EffectScriptCompiler compiler)
    {
        try
        {
            var compilation = compiler.Compile(request);
            ReplaceTheState(new EffectScriptCompiledForInputTypes(request, compilation));
            return compilation.Value;
        }
        catch (SignalStoreValidationException rejection)
        {
            ReplaceTheState(new EffectScriptRejectedForInputTypes(request, rejection.Message));
            throw;
        }
    }

    bool IsFor(EffectScriptCompilationRequest request, SpaceSignalModel space, SpaceFunctionSignatures functionSignatures) =>
        request.FunctionSignatures == functionSignatures && space.HasTheScriptValueTypes(inputPaths, request.InputTypes);

    void ReplaceTheState(EffectScriptState state)
    {
        if (_state.Value is EffectScriptCompiledForInputTypes compiled)
        {
            compiled.Compilation.Dispose();
        }

        _state = state;
    }
}
