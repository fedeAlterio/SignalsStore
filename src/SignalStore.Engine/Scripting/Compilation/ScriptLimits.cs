using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Scripting.Compilation;

public static class ScriptLimits
{
    public const int MaximumSourceLength = InlineComputedScript.MaximumSourceLength;
    public const int MaximumAstNodes = 16_384;
    public const int MaximumAstDepth = 128;
    public const int MaximumLoopIterationsAndLocalFunctionCallsPerRun = 100_000;
    public const int MaximumLocalFunctionCallDepth = 64;
    public const int MaximumTemporalSlotsPerComputed = 256;
    public const int MaximumIdleCachedCompilations = 128;
    public const int MaximumReusableSchemas = 64;
    public const int MaximumInputsSharedByComputedScripts = 256;
}
