using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Scripting.Compilation.Effects;

public sealed record EffectScriptFacts(bool IsAsync, IReadOnlyList<VariablePath> CheckedPaths);
