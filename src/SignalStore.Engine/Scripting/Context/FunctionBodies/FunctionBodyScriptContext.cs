using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public class FunctionBodyScriptContext : SpaceScriptContext
{
    public FunctionBodyScriptContext(FunctionBodyScriptContext source) : base(source)
    {
        NamespacePath = source.NamespacePath;
    }

    internal FunctionBodyScriptContext(IReadOnlyList<object?> inputValues, int[] inputIndexesBySchemaSlot, ScriptTime time, CompiledSpaceFunctionCatalog functions, VariablePath namespacePath)
        : base(inputValues, inputIndexesBySchemaSlot, time, functions)
    {
        NamespacePath = namespacePath;
    }

    internal VariablePath NamespacePath { get; }
}
