using SignalStore.Contracts.Functions;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Functions;

[GenerateSerializer]
public sealed record FunctionParameter([property: Id(0)] FunctionParameterName Name, [property: Id(1)] VariableValueType Type, [property: Id(2)] FunctionParameterDefault Default);

public union FunctionParameterDefault(NoDefaultArgument, DefaultArgument);

[GenerateSerializer]
public sealed record NoDefaultArgument
{
    public static NoDefaultArgument Instance { get; } = new();
}

[GenerateSerializer]
public sealed record DefaultArgument([property: Id(0)] VariableValue Value);
