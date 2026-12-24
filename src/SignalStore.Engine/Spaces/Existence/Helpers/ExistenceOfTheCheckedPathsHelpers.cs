using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces.Protocol.Dtos;
using SignalStore.Engine.Spaces.Partitions.Abstractions;

namespace SignalStore.Engine.Spaces.Existence.Helpers;

public static class ExistenceOfTheCheckedPathsHelpers
{
    public static bool TryReadTheExistenceOfEachCheckedPath(this IVariablesOfOtherPartitions partitions, IReadOnlyList<VariablePath> checkedPaths, out ExistenceAtAPath[] existence)
    {
        existence = new ExistenceAtAPath[checkedPaths.Count];
        var isEveryExistenceKnown = true;
        for (var index = 0; index < existence.Length; index++)
        {
            if (partitions.ExistenceOfThePath(checkedPaths[index]).Value is KnownExistence known)
            {
                existence[index] = new ExistenceAtAPath(checkedPaths[index], known.Exists);
            }
            else
            {
                isEveryExistenceKnown = false;
            }
        }

        return isEveryExistenceKnown;
    }
}
