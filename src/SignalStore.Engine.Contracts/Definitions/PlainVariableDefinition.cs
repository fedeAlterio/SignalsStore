using SignalStore.Contracts.Validation;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions.Helpers;
using SignalStore.Engine.Contracts.Values;
using SignalStore.Engine.Contracts.Values.Helpers;

namespace SignalStore.Engine.Contracts.Definitions;

[GenerateSerializer]
public sealed record PlainVariableDefinition
{
    PlainVariableDefinition(VariableShape shape, VariableValue startValue)
    {
        Shape = shape;
        StartValue = startValue;
    }

    [Id(0)] public VariableShape Shape { get; }

    [Id(1)] public VariableValue StartValue { get; }

    public static PlainVariableDefinition StartingAt(VariableShape shape, VariableValue startValue) =>
        startValue.AcceptAs(shape.ValueType).Value is RejectedVariableValue rejected
            ? throw new SignalStoreValidationException($"The start value does not fit the variable: {rejected.Reason}")
            : new PlainVariableDefinition(shape, startValue);
}
