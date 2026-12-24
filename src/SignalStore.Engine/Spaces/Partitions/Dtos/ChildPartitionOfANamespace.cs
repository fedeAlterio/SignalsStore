using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Partitions.Dtos;

public union ChildPartitionOfANamespace(ChildPartitionMovingToItsOwnGrain, ChildPartitionOnItsOwnGrain);

[GenerateSerializer]
public sealed record ChildPartitionMovingToItsOwnGrain([property: Id(0)] ValuesPersistenceAtAVersion PersistenceToAdopt);

[GenerateSerializer]
public sealed record ChildPartitionOnItsOwnGrain(
    [property: Id(0)] FunctionCatalogVersion AdoptedFunctionsVersion,
    [property: Id(1)] ValuesPersistenceAtAVersion PersistenceToAdopt,
    [property: Id(2)] ValuesPersistenceVersion AdoptedPersistenceVersion);
