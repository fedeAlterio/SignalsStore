using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Effects;

public union EffectScriptState(EffectScriptNotCompiledYet, EffectScriptCompiledForInputTypes, EffectScriptRejectedForInputTypes);

public sealed record EffectScriptNotCompiledYet
{
    public static EffectScriptNotCompiledYet Instance { get; } = new();
}

public sealed record EffectScriptCompiledForInputTypes(EffectScriptCompilationRequest Request, Lease<EffectScriptCompilation> Compilation);

public sealed record EffectScriptRejectedForInputTypes(EffectScriptCompilationRequest Request, string Error);
