using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Spaces.Partitions.Dtos;
using SignalStore.Engine.Spaces.Partitions.Helpers;

namespace SignalStore.Engine.Spaces;

public abstract partial class SpacePartitionGrain
{
    protected ValueTask TellTheChildPartitionsBehindTheFunctions()
    {
        var functions = _functions.FunctionsAtTheirVersion;
        return TellTheChildPartitionsAndSaveWhoAdopted([.. ChildPartitions.ChildPartitionsBehindTheFunctions(functions.Version)], "functions",
            (_, childPartition) => childPartition.AdoptTheFunctionsOfTheSpace(functions),
            (childPartitions, adopted) => childPartitions.WithTheFunctionsAdoptedBy(adopted, functions.Version));
    }

    protected ValueTask TellTheChildPartitionsBehindTheValuesPersistence()
    {
        var persistenceByChildPartition = ChildPartitions.PersistenceOfTheChildPartitionsBehind.ToDictionary();
        return TellTheChildPartitionsAndSaveWhoAdopted(persistenceByChildPartition.Keys, "values persistence",
            (path, childPartition) => childPartition.AdoptTheValuesPersistenceGivenByTheParent(persistenceByChildPartition[path]),
            (childPartitions, adopted) => childPartitions.WithThePersistenceAdoptedBy(adopted, persistenceByChildPartition));
    }

    async ValueTask TellTheChildPartitionsAndSaveWhoAdopted(
        IReadOnlyCollection<VariablePath> toTell,
        string whatIsTold,
        Func<VariablePath, ISpaceNamespaceGrain, ValueTask> tell,
        Func<ChildPartitionsOfThePartition, IReadOnlyList<VariablePath>, ChildPartitionsOfThePartition> withWhatTheyAdopted)
    {
        var outcomes = await AskAFewTogether(toTell, path => TellTheChildPartitionLoggingAFailure(path, whatIsTold, tell));
        var adopted = outcomes.Where(static outcome => outcome.Adopted).Select(static outcome => outcome.ChildPartition).ToList();
        if (adopted.Count > 0)
        {
            await SaveTheChildPartitions(withWhatTheyAdopted(ChildPartitions, adopted));
        }
    }

    async ValueTask<(VariablePath ChildPartition, bool Adopted)> TellTheChildPartitionLoggingAFailure(VariablePath path, string whatIsTold, Func<VariablePath, ISpaceNamespaceGrain, ValueTask> tell)
    {
        try
        {
            await tell(path, ChildPartitionAt(path));
            return (path, true);
        }
        catch (Exception failure)
        {
            _logger.LogWarning(failure, "'{ChildPartition}' of space {SpaceId} did not adopt the latest {WhatIsTold}: it is told again at the next change or activation of its parent.", path, SpaceId, whatIsTold);
            return (path, false);
        }
    }
}
