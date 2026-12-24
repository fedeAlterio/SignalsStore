using SignalStore.Contracts.Values;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

public union ReplicaChange(ExistingReplicatedVariable, MissingReplicatedVariable, ReplicatedValueChange);

[GenerateSerializer]
public sealed record ReplicatedValueChange([property: Id(0)] VariableValue Value, [property: Id(1)] DateTimeOffset ValueChangedAt);
