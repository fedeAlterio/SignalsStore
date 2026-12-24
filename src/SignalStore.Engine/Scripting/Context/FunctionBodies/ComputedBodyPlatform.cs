namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public sealed class ComputedBodyPlatform<TVariables>(FunctionBodyNamespace<TVariables> thisNamespace)
{
    public FunctionBodyNamespace<TVariables> This => thisNamespace;
}
