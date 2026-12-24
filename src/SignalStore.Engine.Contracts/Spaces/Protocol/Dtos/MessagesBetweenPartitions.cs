using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

[GenerateSerializer]
public sealed record MessagesBetweenPartitions(
    [property: Id(0)] IReadOnlyList<VariablePath> PathsToStopFollowing,
    [property: Id(1)] IReadOnlyList<VariablePath> PathsToFollow,
    [property: Id(2)] IReadOnlyList<DeliveredReplicaChange> ReplicaChanges,
    [property: Id(3)] IReadOnlyList<RemoteWrite> Writes,
    [property: Id(4)] IReadOnlyList<VariablePath> PathsToStopWatchingTheExistenceOf,
    [property: Id(5)] IReadOnlyList<VariablePath> PathsToWatchTheExistenceOf,
    [property: Id(6)] IReadOnlyList<DeliveredExistenceChange> ExistenceChanges);
