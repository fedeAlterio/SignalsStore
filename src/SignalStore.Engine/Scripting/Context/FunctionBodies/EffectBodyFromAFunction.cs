using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public sealed class EffectBodyFromAFunction
{
    internal EffectBodyFromAFunction(EffectFunctionBodyBinding binding)
    {
        Binding = binding;
    }

    internal EffectFunctionBodyBinding Binding { get; }
}
