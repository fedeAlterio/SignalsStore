using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Values;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Existence;
using SignalStore.Engine.Spaces.Replicas;

namespace SignalStore.Engine.Spaces.Partitions.Abstractions;

public interface IVariablesOfOtherPartitions
{
    bool HoldsThePathHere(VariablePath path);

    ExistenceOfAPathOfAnotherPartition ExistenceOfThePath(VariablePath path);

    ValueTask<VariableSnapshot?> FindTheVariableInTheGrainHoldingIt(VariablePath path);

    ValueTask<WriteOutcome> WriteTheValueInTheGrainHoldingIt(ValueWrite write);

    ValueTask<bool> HoldsAVariableOrANamespaceInTheGrainHoldingIt(VariablePath path);

    void WriteTheReplicatedVariableAtItsOwner(VariableReplicaSignalModel replica, VariableValue value);
}
