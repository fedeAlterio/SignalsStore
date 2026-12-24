using SignalsDotnet;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Model.Helpers;

namespace SignalStore.Engine.Spaces.Replicas.Helpers;

public static class SpaceReplicationHelpers
{
    extension(SpaceSignalModel space)
    {
        public VariablesDescribedByTheirOwner DescribeTheVariablesToReplicateAt(IReadOnlyList<VariablePath> paths, SpacePartitionIdentity owner) =>
            new(owner, [.. paths.Select(path => new ReplicatedVariableAtAPath(path, space.ReplicatedVariableAt(path)))]);

        public ReplicatedVariable ReplicatedVariableAt(VariablePath path)
        {
            using (Signal.UntrackedScope())
            {
                return space.FindVariable(path) is { } variable ? variable.ToExistingReplicatedVariable() : MissingReplicatedVariable.Instance;
            }
        }
    }

    extension(SpaceVariableSignalModel variable)
    {
        public ExistingReplicatedVariable ToExistingReplicatedVariable() =>
            new(variable.Kind.Definition, variable.ValueWithoutTrackingIt(), variable.ValueChangedAtWithoutTrackingIt());
    }
}
