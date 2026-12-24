using System.Collections.Immutable;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Spaces.Dtos;
using SignalStore.Engine.Spaces.Existence.Dtos;
using SignalStore.Engine.Spaces.Helpers;
using SignalStore.Engine.Spaces.Model;
using SignalStore.Engine.Spaces.Replicas.Dtos;
using SignalStore.Engine.Spaces.Replicas.Helpers;

namespace SignalStore.Engine.Spaces.ValuesPersistence.Helpers;

public static class SpaceSaveHelpers
{
    public static SpaceGrainState WithTheCurrentCopyOf(this SpaceGrainState saved, IEnumerable<VariablePath> stalePaths, SpaceSignalModel space)
    {
        var variablesByPath = saved.VariablesByPath.ToBuilder();
        var replicasByPath = saved.ReplicasByPath.ToBuilder();
        var existenceReplicasByPath = saved.ExistenceReplicasByPath.ToBuilder();
        foreach (var path in stalePaths)
        {
            variablesByPath.ReplaceOrRemoveTheSavedCopyOfTheVariable(path, space);
            replicasByPath.ReplaceOrRemoveTheSavedCopyOfTheReplica(path, space);
            existenceReplicasByPath.ReplaceOrRemoveTheSavedCopyOfTheExistenceReplica(path, space);
        }

        return saved with
        {
            VariablesByPath = variablesByPath.ToImmutable(),
            ReplicasByPath = replicasByPath.ToImmutable(),
            ExistenceReplicasByPath = existenceReplicasByPath.ToImmutable(),
            NamespacesByPath = space.NamespacesByPath
        };
    }

    static void ReplaceOrRemoveTheSavedCopyOfTheVariable(this ImmutableDictionary<VariablePath, SavedVariable>.Builder variablesByPath, VariablePath path, SpaceSignalModel space)
    {
        if (space.FindVariable(path) is { } variable)
        {
            variablesByPath[path] = variable.ToSavedVariable();
        }
        else
        {
            variablesByPath.Remove(path);
        }
    }

    static void ReplaceOrRemoveTheSavedCopyOfTheExistenceReplica(this ImmutableDictionary<VariablePath, ReplicatedExistence>.Builder existenceReplicasByPath, VariablePath path, SpaceSignalModel space)
    {
        if (space.ExistenceReplicasByPath.TryGetValue(path, out var replica))
        {
            existenceReplicasByPath[path] = replica;
        }
        else
        {
            existenceReplicasByPath.Remove(path);
        }
    }

    static void ReplaceOrRemoveTheSavedCopyOfTheReplica(this ImmutableDictionary<VariablePath, SavedVariableReplica>.Builder replicasByPath, VariablePath path, SpaceSignalModel space)
    {
        if (space.FindReplica(path) is { } replica)
        {
            replicasByPath[path] = replica.ToSavedReplica();
        }
        else
        {
            replicasByPath.Remove(path);
        }
    }
}
