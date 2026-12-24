using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Spaces.Model.Abstractions;

public interface IVariableUsedByScripts
{
    VariablePath Path { get; }

    VariableValueType ValueType { get; }

    VariableValue Value { get; }

    VariableValue ValueWithoutTrackingIt();

    DateTimeOffset ValueChangedAtWithoutTrackingIt();
}
