using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer]
public sealed record ValueWrite(
    [property: Id(0)] VariablePath Path,
    [property: Id(1)] VariableValue Value,
    [property: Id(2)] MeasurementTime Time);
