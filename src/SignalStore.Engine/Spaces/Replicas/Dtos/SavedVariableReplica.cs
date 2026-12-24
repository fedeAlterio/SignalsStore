using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

namespace SignalStore.Engine.Spaces.Replicas.Dtos;

[GenerateSerializer]
public sealed record SavedVariableReplica([property: Id(0)] SpacePartitionIdentity Owner, [property: Id(1)] ReplicatedVariable Replicated, [property: Id(2)] CrossGrainOrder LastAppliedOrder);
