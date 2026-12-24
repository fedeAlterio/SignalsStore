using System.Collections.Immutable;
using SignalStore.Contracts.Paths;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Persistence.Helpers;
using SignalStore.Engine.Spaces.Partitions.Dtos;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class ChildPartitionPersistenceHelpers
{
    extension(ChildPartitionOfANamespace childPartition)
    {
        public ValuesPersistenceAtAVersion PersistenceToAdopt => childPartition.Value switch
        {
            ChildPartitionMovingToItsOwnGrain moving => moving.PersistenceToAdopt,
            ChildPartitionOnItsOwnGrain onItsOwnGrain => onItsOwnGrain.PersistenceToAdopt,
            _ => throw new InvalidOperationException("A child partition always holds one of its cases.")
        };

        public ChildPartitionOfANamespace WithThePersistenceToAdopt(ValuesPersistenceInUse persistence)
        {
            var given = childPartition.PersistenceToAdopt.ChangedTo(persistence);
            return childPartition.Value is ChildPartitionOnItsOwnGrain onItsOwnGrain
                ? onItsOwnGrain with { PersistenceToAdopt = given }
                : new ChildPartitionMovingToItsOwnGrain(given);
        }
    }

    extension(ChildPartitionsOfThePartition childPartitions)
    {
        public IEnumerable<KeyValuePair<VariablePath, ValuesPersistenceAtAVersion>> PersistenceOfTheChildPartitionsBehind =>
            childPartitions.ByNamespacePath
                .Where(static child => child.Value.Value is ChildPartitionOnItsOwnGrain onItsOwnGrain && onItsOwnGrain.PersistenceToAdopt.Version.IsNewerThan(onItsOwnGrain.AdoptedPersistenceVersion))
                .Select(static child => KeyValuePair.Create(child.Key, child.Value.PersistenceToAdopt));

        public ChildPartitionsOfThePartition WithThePersistenceOfTheChildPartition(VariablePath namespacePath, ValuesPersistenceInUse persistence) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.SetItem(namespacePath, childPartitions.ByNamespacePath[namespacePath].WithThePersistenceToAdopt(persistence)) };

        public ChildPartitionsOfThePartition WithThePersistenceInheritedByTheChildPartitions(ValuesPersistenceInUse persistence) =>
            childPartitions with
            {
                ByNamespacePath = childPartitions.ByNamespacePath.SetItems(childPartitions.ByNamespacePath
                    .Where(static child => !child.Value.PersistenceToAdopt.InUse.IsChosenByTheNamespace(child.Key))
                    .Select(child => KeyValuePair.Create(child.Key, child.Value.WithThePersistenceToAdopt(persistence))))
            };

        public ChildPartitionsOfThePartition WithThePersistenceAdoptedBy(IEnumerable<VariablePath> namespacePaths, IReadOnlyDictionary<VariablePath, ValuesPersistenceAtAVersion> adoptedPersistence) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.ReplaceEachChildOnItsOwnGrain(namespacePaths, (path, child) => child with { AdoptedPersistenceVersion = adoptedPersistence[path].Version }) };
    }

    public static void RejectChoosingThePersistenceOfANamespaceOnTheGrainOfItsParent(this ChildPartitionsOfThePartition childPartitions, VariablePath namespacePath)
    {
        if (!childPartitions.ByNamespacePath.ContainsKey(namespacePath))
        {
            throw new SignalStoreValidationException($"'{namespacePath}' runs on the grain of its parent and saves its values with it: move it to its own grain before choosing its persistence.");
        }
    }

    public static void RejectAPersistenceChosenForANamespaceOnTheGrainOfItsParent(this ChildPartitionsOfThePartition childPartitions, VariablePath namespacePath, ValuesPersistenceChoice persistence)
    {
        if (persistence.Value is ChosenValuesPersistence && !childPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath))
        {
            throw new SignalStoreValidationException($"'{namespacePath}' would run on the grain of its parent and save its values with it: only a namespace created below one whose every child runs on its own grain can choose its persistence.");
        }
    }

    public static ImmutableDictionary<VariablePath, ChildPartitionOfANamespace> ReplaceEachChildOnItsOwnGrain(
        this ImmutableDictionary<VariablePath, ChildPartitionOfANamespace> childPartitions,
        IEnumerable<VariablePath> namespacePaths,
        Func<VariablePath, ChildPartitionOnItsOwnGrain, ChildPartitionOnItsOwnGrain> replace)
    {
        var replaced = childPartitions.ToBuilder();
        foreach (var path in namespacePaths)
        {
            if (childPartitions.TryGetValue(path, out var child) && child.Value is ChildPartitionOnItsOwnGrain onItsOwnGrain)
            {
                replaced[path] = replace(path, onItsOwnGrain);
            }
        }

        return replaced.ToImmutable();
    }
}
