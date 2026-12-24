using SignalStore.Engine.Scripting.SpaceFunctions;

namespace SignalStore.Engine.Scripting.Context;

public class SpaceActionScriptContext : SpaceScriptContext
{
    readonly int[] _writeIndexesBySchemaSlot;
    readonly StagedVariableWrites _stagedWrites;

    public SpaceActionScriptContext(SpaceActionScriptContext source) : base(source)
    {
        _writeIndexesBySchemaSlot = source._writeIndexesBySchemaSlot;
        _stagedWrites = source._stagedWrites;
        Platform = source.Platform;
    }

    internal SpaceActionScriptContext(IReadOnlyList<object?> inputValues, int[] inputIndexesBySchemaSlot, int[] writeIndexesBySchemaSlot, ScriptTime time, CompiledSpaceFunctionCatalog functions, StagedVariableWrites stagedWrites, ActionPlatform platform)
        : base(inputValues, inputIndexesBySchemaSlot, time, functions)
    {
        _writeIndexesBySchemaSlot = writeIndexesBySchemaSlot;
        _stagedWrites = stagedWrites;
        Platform = platform;
    }

    public ActionPlatform Platform { get; }

    public void WriteVariable<T>(int slot, T value) => _stagedWrites.Stage(_writeIndexesBySchemaSlot[slot], value);
}
