using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

[GenerateSerializer]
public sealed record VariablesDescribedByTheirOwner([property: Id(0)] SpacePartitionIdentity Owner, [property: Id(1)] IReadOnlyList<ReplicatedVariableAtAPath> Variables);

[GenerateSerializer]
public sealed record ReplicatedVariableAtAPath([property: Id(0)] VariablePath Path, [property: Id(1)] ReplicatedVariable Variable);
