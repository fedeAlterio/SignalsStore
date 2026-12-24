using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;

namespace SignalStore.Engine.Spaces.Actions;

public sealed record ActionCompilationForItsRequest(ActionScriptCompilationRequest Request, ScriptPreparation<ActionScriptCompilation> Preparation) : IDisposable
{
    public void Dispose()
    {
        if (Preparation.Value is PreparedScript<ActionScriptCompilation> prepared)
        {
            prepared.Compilation.Dispose();
        }
    }
}
