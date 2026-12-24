using ScriptFoundry;
using SignalStore.Engine.Contracts.Tools;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed record SpaceFunctionSignature(string Name, ValueEqualList<ScriptParameter> Parameters, Type ReturnType)
{
    public ScriptContextFunctionDefinition ToScriptFunctionDefinition() => new(Name, Parameters, ReturnType);

    public override string ToString() => $"{ReturnType.FullName} {Name}({string.Join(',', Parameters.Select(static parameter => $"{parameter.Type.FullName} {parameter.Name}"))})";
}
