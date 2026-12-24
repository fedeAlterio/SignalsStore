using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Replicas.Dtos;

namespace SignalStore.Engine.Spaces.Replicas.Helpers;

public static class VariableReplicaHelpers
{
    public static SavedVariableReplica ToSavedReplica(this VariableReplicaSignalModel replica) =>
        new(replica.Owner, replica.ReplicatedWithoutTrackingIt(), replica.LastAppliedOrder);

    public static VariableReplicaSignalModel ToReplicaSignalModel(this SavedVariableReplica saved, VariablePath path) =>
        new(path, saved.Owner, saved.Replicated, saved.LastAppliedOrder);
}
