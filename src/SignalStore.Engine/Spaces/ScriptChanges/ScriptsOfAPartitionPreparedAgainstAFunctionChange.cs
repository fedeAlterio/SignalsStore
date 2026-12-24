using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects;

namespace SignalStore.Engine.Spaces.ScriptChanges;

public sealed class ScriptsOfAPartitionPreparedAgainstAFunctionChange(
    ScriptsPreparedAgainstAChange<ComputedScriptCompilation> computed,
    ScriptsPreparedAgainstAChange<EffectScriptCompilation> effects,
    ScriptsPreparedAgainstAChange<ActionScriptCompilation> actions) : IDisposable
{
    public static ScriptsOfAPartitionPreparedAgainstAFunctionChange NoScriptToPrepare() => new(new([]), new([]), new([]));

    public void RejectAScriptTheChangeWouldStopCompiling()
    {
        computed.RejectAScriptTheChangeWouldStopCompiling();
        effects.RejectAScriptTheChangeWouldStopCompiling();
        actions.RejectAScriptTheChangeWouldStopCompiling();
    }

    public void AdoptEveryScript()
    {
        computed.AdoptEveryScript();
        effects.AdoptEveryScript();
        actions.AdoptEveryScript();
    }

    public void Dispose()
    {
        computed.Dispose();
        effects.Dispose();
        actions.Dispose();
    }
}
