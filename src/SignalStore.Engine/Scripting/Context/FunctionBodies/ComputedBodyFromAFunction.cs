using SignalStore.Engine.Contracts.Definitions;
using SignalStore.Engine.Contracts.Functions;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public sealed class ComputedBodyFromAFunction
{
    internal ComputedBodyFromAFunction(ComputedBodyFunctionDefinition function, ComputedFunctionBodyBinding binding)
    {
        Function = function;
        Binding = binding;
    }

    internal ComputedBodyFunctionDefinition Function { get; }

    internal ComputedFunctionBodyBinding Binding { get; }
}
