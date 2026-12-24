using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Scripting.SpaceFunctions.Helpers;
using SignalStore.Engine.Scripting.Values.Helpers;
using SignalStore.Engine.Spaces.Computed.Abstractions;
using SignalStore.Engine.Spaces.Computed.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Computed;

public sealed class ComputedScriptForItsInputTypes(InlineComputedScript script, ComputedResultShape resultShape, Action<ComputedScriptFacts> whenANewCompilationIsAdopted) : IDisposable
{
    ComputedScriptState _state = ComputedScriptNotCompiledYet.Instance;

    public ComputedScriptCompiledForInputTypes CompilationMatching(IComputedScriptInputs inputs, ComputedScriptCompiler compiler, CompiledSpaceFunctionCatalog functions) => _state.Value switch
    {
        ComputedScriptCompiledForInputTypes compiled when compiled.Request.IsFor(inputs, functions) => WithTheFactsOfTheFunctionsInUse(compiled, functions),
        ComputedScriptRejectedForInputTypes rejected when rejected.Request.IsFor(inputs, functions) => throw new SignalStoreValidationException(rejected.Error),
        _ => CompileForTheInputTypes(CompilationRequestFor(inputs.ReadTheInputTypes(), functions.Signatures), compiler, functions)
    };

    public ComputedScriptCompilationRequest CompilationRequestFor(Type[] inputTypes, SpaceFunctionSignatures functionSignatures) =>
        new(script.Source, script.DependsOn, inputTypes, resultShape.ValueType.ScriptValueType(), functionSignatures);

    public void AdoptThePreparedScript(ComputedScriptCompilationRequest request, ScriptPreparation<ComputedScriptCompilation> preparation, CompiledSpaceFunctionCatalog functions)
    {
        switch (preparation.Value)
        {
            case PreparedScript<ComputedScriptCompilation> prepared:
                AdoptTheCompilation(request, prepared.Compilation, functions);
                break;
            case ScriptThatDoesNotCompile rejected:
                ReplaceTheState(new ComputedScriptRejectedForInputTypes(request, rejected.Error));
                break;
        }
    }

    public void Dispose() => ReplaceTheState(ComputedScriptNotCompiledYet.Instance);

    ComputedScriptCompiledForInputTypes CompileForTheInputTypes(ComputedScriptCompilationRequest request, ComputedScriptCompiler compiler, CompiledSpaceFunctionCatalog functions)
    {
        try
        {
            return AdoptTheCompilation(request, compiler.Compile(request), functions);
        }
        catch (SignalStoreValidationException rejection)
        {
            ReplaceTheState(new ComputedScriptRejectedForInputTypes(request, rejection.Message));
            throw;
        }
    }

    ComputedScriptCompiledForInputTypes AdoptTheCompilation(ComputedScriptCompilationRequest request, Lease<ComputedScriptCompilation> compilation, CompiledSpaceFunctionCatalog functions)
    {
        var compiled = new ComputedScriptCompiledForInputTypes(request, compilation, functions, compilation.Value.Facts.IncludingTheFunctionsItCalls(functions));
        ReplaceTheState(compiled);
        whenANewCompilationIsAdopted(compiled.FactsIncludingTheCalledFunctions);
        return compiled;
    }

    ComputedScriptCompiledForInputTypes WithTheFactsOfTheFunctionsInUse(ComputedScriptCompiledForInputTypes compiled, CompiledSpaceFunctionCatalog functions)
    {
        if (ReferenceEquals(compiled.FunctionsItsFactsCameFrom, functions))
        {
            return compiled;
        }

        var refreshed = compiled with { FunctionsItsFactsCameFrom = functions, FactsIncludingTheCalledFunctions = compiled.Compilation.Value.Facts.IncludingTheFunctionsItCalls(functions) };
        _state = refreshed;
        whenANewCompilationIsAdopted(refreshed.FactsIncludingTheCalledFunctions);
        return refreshed;
    }

    void ReplaceTheState(ComputedScriptState state)
    {
        if (_state.Value is ComputedScriptCompiledForInputTypes compiled)
        {
            compiled.Compilation.Dispose();
        }

        _state = state;
    }
}
