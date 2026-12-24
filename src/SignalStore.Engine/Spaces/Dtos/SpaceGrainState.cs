using System.Collections.Immutable;
using SignalStore.Contracts.Actions;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Contracts.Tree;
using SignalStore.Engine.Spaces.Existence.Dtos;
using SignalStore.Engine.Spaces.Partitions.Dtos;
using SignalStore.Engine.Spaces.Replicas.Dtos;
using SignalStore.Engine.Spaces.VariableIndex.Dtos;

namespace SignalStore.Engine.Spaces.Dtos;

[GenerateSerializer]
public sealed record SpaceGrainState
{
    [Id(0)] public ImmutableDictionary<VariablePath, SavedVariable> VariablesByPath { get; init; } = ImmutableDictionary<VariablePath, SavedVariable>.Empty;

    [Id(3)] public ImmutableDictionary<ActionName, ActionDefinition> ActionsByName { get; init; } = ImmutableDictionary<ActionName, ActionDefinition>.Empty;

    [Id(4)] public ImmutableDictionary<VariablePath, NamespaceDefinition> NamespacesByPath { get; init; } = ImmutableDictionary<VariablePath, NamespaceDefinition>.Empty;

    [Id(5)] public EffectCreationsInTheCurrentMinute? EffectCreationsInTheCurrentMinute { get; init; }

    [Id(10)] public ChildPartitionsOfThePartition ChildPartitions { get; init; } = ChildPartitionsOfThePartition.None;

    [Id(11)] public SpaceFunctionsAtAVersion Functions { get; init; } = SpaceFunctionsAtAVersion.None;

    [Id(12)] public long CrossGrainEpoch { get; init; }

    [Id(13)] public ImmutableDictionary<VariablePath, SavedVariableReplica> ReplicasByPath { get; init; } = ImmutableDictionary<VariablePath, SavedVariableReplica>.Empty;

    [Id(14)] public ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>> ConsumersByFollowedPath { get; init; } = ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>>.Empty;

    [Id(15)] public ImmutableDictionary<SpacePartitionIdentity, ImmutableDictionary<VariablePath, RemoteWrite>> PendingRemoteWritesByOwner { get; init; } = ImmutableDictionary<SpacePartitionIdentity, ImmutableDictionary<VariablePath, RemoteWrite>>.Empty;

    [Id(16)] public ImmutableDictionary<SpacePartitionIdentity, ImmutableDictionary<VariablePath, CrossGrainOrder>> LastAppliedRemoteWriteOrdersByWriter { get; init; } = ImmutableDictionary<SpacePartitionIdentity, ImmutableDictionary<VariablePath, CrossGrainOrder>>.Empty;

    [Id(17)] public ImmutableDictionary<VariablePath, ReplicatedExistence> ExistenceReplicasByPath { get; init; } = ImmutableDictionary<VariablePath, ReplicatedExistence>.Empty;

    [Id(18)] public ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>> ExistenceWatchersByPath { get; init; } = ImmutableDictionary<VariablePath, ImmutableHashSet<SpacePartitionIdentity>>.Empty;

    [Id(19)] public ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>> PathsToStopFollowingByOwner { get; init; } = ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>>.Empty;

    [Id(20)] public ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>> PathsToStopWatchingTheExistenceOfByOwner { get; init; } = ImmutableDictionary<SpacePartitionIdentity, ImmutableHashSet<VariablePath>>.Empty;

    [Id(21)] public ValuesPersistenceAtAVersion ValuesPersistence { get; init; } = ValuesPersistenceAtAVersion.BeforeAnyChange;

    [Id(22)] public bool IsDeleted { get; init; }

    [Id(24)] public TreePathsStillToIndex TreePathsStillToIndex { get; init; } = new TreePathsToIndex(EveryTreePathToIndex.Instance);
}
