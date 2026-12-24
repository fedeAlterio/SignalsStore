using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Dtos;
using SignalStore.Engine.Spaces.Existence;
using SignalStore.Engine.Spaces.Partitions.Abstractions;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain : IVariablesOfOtherPartitions
{
    public ValueTask<bool> HoldsAVariableOrANamespaceAt(VariablePath path)
    {
        RejectAPathOwnedByAnotherPartition(path);
        return ValueTask.FromResult(_space.HoldsAVariableOrANamespaceAt(path));
    }

    bool IVariablesOfOtherPartitions.HoldsThePathHere(VariablePath path) => OwnsThePath(path);

    ExistenceOfAPathOfAnotherPartition IVariablesOfOtherPartitions.ExistenceOfThePath(VariablePath path) => _existenceOfOtherPartitions.ExistenceOfThePath(path);

    async ValueTask<VariableSnapshot?> IVariablesOfOtherPartitions.FindTheVariableInTheGrainHoldingIt(VariablePath path) =>
        (await _topology.Directory.CallThePartitionOwning(SpaceId, path, partition => partition.GetVariables([path]))).SingleOrDefault();

    async ValueTask<WriteOutcome> IVariablesOfOtherPartitions.WriteTheValueInTheGrainHoldingIt(ValueWrite write) =>
        (await _topology.Directory.CallThePartitionOwning(SpaceId, write.Path, partition => partition.WriteValues([write]))).OutcomesInWriteOrder[0];

    ValueTask<bool> IVariablesOfOtherPartitions.HoldsAVariableOrANamespaceInTheGrainHoldingIt(VariablePath path) =>
        _topology.Directory.CallThePartitionOwning(SpaceId, path, partition => partition.HoldsAVariableOrANamespaceAt(path));
}
