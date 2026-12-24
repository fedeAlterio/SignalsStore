using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Model;

namespace SignalStore.Engine.Spaces.Replicas;

public union ObservedFollowedVariable(ObservedExistingVariable, MissingReplicatedVariable);

public sealed record ObservedExistingVariable(SpaceVariableSignalModel Variable, VariableValue Value);
