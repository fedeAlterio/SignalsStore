using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Actions.Helpers;

public static class ActionParameterTypeHelpers
{
    public static VariableValueType ToVariableValueType(this ActionParameterType type) => type switch
    {
        ActionParameterType.Integer => new IntegerType(),
        ActionParameterType.Float => new FloatType(),
        ActionParameterType.Boolean => new BooleanType(),
        ActionParameterType.String => new StringType(),
        ActionParameterType.Json => new JsonType(),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "An action parameter has one of the five types.")
    };
}
