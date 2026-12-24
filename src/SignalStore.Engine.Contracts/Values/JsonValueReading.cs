using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Values;

public union JsonValueReading(ValueReadFromJson, RejectedVariableValue);

public sealed record ValueReadFromJson(VariableValue Value);
