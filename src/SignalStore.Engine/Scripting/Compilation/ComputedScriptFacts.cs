using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Scripting.Compilation;

public sealed record ComputedScriptFacts(
    bool UsesTime,
    bool ReadsPreviousValueClockOrRandomness,
    IReadOnlyList<string> TemporalSlotKeys,
    IReadOnlyList<VariablePath> ReadVariablePaths,
    IReadOnlyList<string> CalledFunctions)
{
    public bool ResultCanChangeWithoutTheValuesItRead => UsesTime || ReadsPreviousValueClockOrRandomness;
}
