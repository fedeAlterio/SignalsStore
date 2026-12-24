using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Spaces.Computed.Abstractions;

namespace SignalStore.Engine.Spaces.Computed.Helpers;

public static class ComputedScriptRequestHelpers
{
    public static bool IsFor(this ComputedScriptCompilationRequest request, IComputedScriptInputs inputs, CompiledSpaceFunctionCatalog functions) =>
        request.FunctionSignatures == functions.Signatures && inputs.HaveTheInputTypes(request.InputTypes);
}
