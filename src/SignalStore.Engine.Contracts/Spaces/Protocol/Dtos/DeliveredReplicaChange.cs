using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

[GenerateSerializer]
public sealed record DeliveredReplicaChange([property: Id(0)] VariablePath Path, [property: Id(1)] ReplicaChange Change, [property: Id(2)] CrossGrainOrder Order);
