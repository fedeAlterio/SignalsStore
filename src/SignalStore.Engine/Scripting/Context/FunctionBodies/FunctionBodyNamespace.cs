namespace SignalStore.Engine.Scripting.Context.FunctionBodies;

public sealed class FunctionBodyNamespace<TVariables>(string path, TVariables variables)
{
    public string Path => path;

    public TVariables Variables => variables;
}
