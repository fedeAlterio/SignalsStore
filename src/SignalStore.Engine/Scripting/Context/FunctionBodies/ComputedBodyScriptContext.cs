using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public class ComputedBodyScriptContext<TVariables> : FunctionBodyScriptContext
{
    public ComputedBodyScriptContext(FunctionBodyScriptContext source) : base(source)
    {
    }

    public ComputedBodyPlatform<TVariables> Platform => new(new FunctionBodyNamespace<TVariables>(NamespacePath.Text, ((IScriptContextVariables<TVariables>)this).Variables));
}
