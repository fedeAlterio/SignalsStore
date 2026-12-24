using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Computed;

public union ComputedScriptState(ComputedScriptNotCompiledYet, ComputedScriptCompiledForInputTypes, ComputedScriptRejectedForInputTypes);

public sealed record ComputedScriptNotCompiledYet
{
    public static ComputedScriptNotCompiledYet Instance { get; } = new();
}

public sealed record ComputedScriptCompiledForInputTypes(
    ComputedScriptCompilationRequest Request,
    Lease<ComputedScriptCompilation> Compilation,
    CompiledSpaceFunctionCatalog FunctionsItsFactsCameFrom,
    ComputedScriptFacts FactsIncludingTheCalledFunctions);

public sealed record ComputedScriptRejectedForInputTypes(ComputedScriptCompilationRequest Request, string Error);
