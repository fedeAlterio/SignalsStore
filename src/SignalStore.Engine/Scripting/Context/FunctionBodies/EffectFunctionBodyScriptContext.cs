using SignalStore.Contracts.Paths;
using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public class EffectFunctionBodyScriptContext : FunctionBodyScriptContext
{
    readonly int[] _writeIndexesBySchemaSlot;
    readonly StagedVariableWrites _stagedWrites;

    public EffectFunctionBodyScriptContext(EffectFunctionBodyScriptContext source) : base(source)
    {
        _writeIndexesBySchemaSlot = source._writeIndexesBySchemaSlot;
        _stagedWrites = source._stagedWrites;
        EffectPlatform = source.EffectPlatform;
    }

    internal EffectFunctionBodyScriptContext(
        IReadOnlyList<object?> inputValues,
        int[] inputIndexesBySchemaSlot,
        int[] writeIndexesBySchemaSlot,
        ScriptTime time,
        CompiledSpaceFunctionCatalog functions,
        VariablePath namespacePath,
        StagedVariableWrites stagedWrites,
        EffectPlatform effectPlatform)
        : base(inputValues, inputIndexesBySchemaSlot, time, functions, namespacePath)
    {
        _writeIndexesBySchemaSlot = writeIndexesBySchemaSlot;
        _stagedWrites = stagedWrites;
        EffectPlatform = effectPlatform;
    }

    internal EffectPlatform EffectPlatform { get; }

    public void WriteVariable<T>(int slot, T value) => _stagedWrites.Stage(_writeIndexesBySchemaSlot[slot], value);
}
