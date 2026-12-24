using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

[GenerateSerializer]
public sealed record ExistenceDescribedByTheOwner([property: Id(0)] SpacePartitionIdentity Owner, [property: Id(1)] IReadOnlyList<ExistenceAtAPath> Paths);

[GenerateSerializer]
public sealed record ExistenceAtAPath([property: Id(0)] VariablePath Path, [property: Id(1)] bool Exists);
