using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Spaces.Dtos;

[GenerateSerializer, Immutable]
public sealed record JsonValueWrite(
    [property: Id(0)] VariablePath Path,
    [property: Id(1)] ReceivedJsonValue Value,
    [property: Id(2)] MeasurementTime Time);
