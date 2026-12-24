using SignalStore.Engine.Scripting.Compilation;

namespace SignalStore.Engine.Spaces.ScriptChanges;

public sealed record ScriptPreparedAgainstAChange<TCompilation>(
    string Name,
    ScriptPreparation<TCompilation> Preparation,
    Func<bool> CompiledBeforeTheChange,
    Action<ScriptPreparation<TCompilation>> Adopt)
    where TCompilation : class, IDisposable;
