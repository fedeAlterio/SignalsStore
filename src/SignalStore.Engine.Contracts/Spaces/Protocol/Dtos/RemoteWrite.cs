using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

[GenerateSerializer]
public sealed record RemoteWrite([property: Id(0)] VariablePath Path, [property: Id(1)] VariableValue Value, [property: Id(2)] CrossGrainOrder Order);
