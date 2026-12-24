using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Definitions;

namespace SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;

public union ReplicatedVariable(ExistingReplicatedVariable, MissingReplicatedVariable);

[GenerateSerializer]
public sealed record ExistingReplicatedVariable([property: Id(0)] VariableDefinition Definition, [property: Id(1)] VariableValue Value, [property: Id(2)] DateTimeOffset ValueChangedAt);

[GenerateSerializer]
public sealed record MissingReplicatedVariable
{
    public static MissingReplicatedVariable Instance { get; } = new();
}
