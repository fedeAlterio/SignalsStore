using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;

namespace SignalStore.Engine.Spaces.Existence.Dtos;

[GenerateSerializer]
public sealed record ReplicatedExistence([property: Id(0)] SpacePartitionIdentity Owner, [property: Id(1)] bool Exists, [property: Id(2)] CrossGrainOrder LastAppliedOrder);
