using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public class EffectBodyScriptContext<TVariables> : EffectFunctionBodyScriptContext
{
    public EffectBodyScriptContext(EffectFunctionBodyScriptContext source) : base(source)
    {
    }

    public EffectBodyPlatform<TVariables> Platform => new(new FunctionBodyNamespace<TVariables>(NamespacePath.Text, ((IScriptContextVariables<TVariables>)this).Variables), EffectPlatform);
}
