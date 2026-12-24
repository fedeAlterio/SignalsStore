using System.Collections.Immutable;
using SignalStore.Contracts.Namespaces;
using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Contracts.Persistence;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Spaces.Partitions.Dtos;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class ChildPartitionsOfThePartitionHelpers
{
    extension(ChildPartitionsOfThePartition childPartitions)
    {
        public bool HasNoChildPartition => childPartitions.ByNamespacePath.IsEmpty && childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.IsEmpty;

        public IEnumerable<VariablePath> NamespacesMovingToTheirOwnGrain =>
            childPartitions.ByNamespacePath.Where(static child => child.Value.Value is ChildPartitionMovingToItsOwnGrain).Select(static child => child.Key);

        public ChildPartitionRouting RoutingOfTheChildPartitions() => new(
            [.. childPartitions.ByNamespacePath
                .Where(child => child.Value.Value is ChildPartitionOnItsOwnGrain && !childPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(child.Key))
                .Select(static child => child.Key)],
            childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain);

        public bool RunsOnItsOwnGrainBecauseItsParentAsksForIt(VariablePath namespacePath) =>
            namespacePath.HasParent && childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Contains(namespacePath.Parent);

        public bool IsOnItsOwnGrain(VariablePath namespacePath) =>
            childPartitions.ByNamespacePath.HasOnItsOwnGrain(namespacePath);

        public GrainOfANamespace GrainOf(VariablePath namespacePath) =>
            !childPartitions.IsOnItsOwnGrain(namespacePath) ? GrainOfANamespace.OfTheNamespaceAbove
            : childPartitions.RunsOnItsOwnGrainBecauseItsParentAsksForIt(namespacePath) ? GrainOfANamespace.ItsOwnAskedByTheNamespaceAbove
            : GrainOfANamespace.ItsOwn;

        public bool IsMovingToItsOwnGrain(VariablePath namespacePath) =>
            childPartitions.ByNamespacePath.TryGetValue(namespacePath, out var child) && child.Value is ChildPartitionMovingToItsOwnGrain;

        public IEnumerable<VariablePath> ChildPartitionsBehindTheFunctions(FunctionCatalogVersion version) =>
            childPartitions.ByNamespacePath
                .Where(child => child.Value.Value is ChildPartitionOnItsOwnGrain onItsOwnGrain && version.IsNewerThan(onItsOwnGrain.AdoptedFunctionsVersion))
                .Select(static child => child.Key);

        public ChildPartitionsOfThePartition WithTheNamespaceMovingToItsOwnGrain(VariablePath namespacePath, ValuesPersistenceInUse persistence) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.SetItem(namespacePath, new ChildPartitionMovingToItsOwnGrain(ValuesPersistenceAtAVersion.FirstGiven(persistence))) };

        public ChildPartitionsOfThePartition WithTheNamespacesMovingAgain(IReadOnlyList<VariablePath> namespacePaths) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.SetItems(namespacePaths.Select(path => KeyValuePair.Create<VariablePath, ChildPartitionOfANamespace>(path, new ChildPartitionMovingToItsOwnGrain(childPartitions.ByNamespacePath[path].PersistenceToAdopt)))) };

        public ChildPartitionsOfThePartition WithTheNamespaceOnItsOwnGrain(VariablePath namespacePath, FunctionCatalogVersion adoptedFunctions, ValuesPersistenceVersion adoptedPersistence) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.SetItem(namespacePath, new ChildPartitionOnItsOwnGrain(adoptedFunctions, childPartitions.ByNamespacePath[namespacePath].PersistenceToAdopt, adoptedPersistence)) };

        public ChildPartitionsOfThePartition WithTheNamespaceOnItsOwnGrainToldEverythingAgain(VariablePath namespacePath) =>
            childPartitions.WithTheNamespaceOnItsOwnGrain(namespacePath, FunctionCatalogVersion.First, ValuesPersistenceVersion.BeforeAnyChange);

        public ChildPartitionsOfThePartition WithTheFunctionsAdoptedBy(IEnumerable<VariablePath> namespacePaths, FunctionCatalogVersion adoptedFunctions) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.ReplaceEachChildOnItsOwnGrain(namespacePaths, (_, child) => child with { AdoptedFunctionsVersion = adoptedFunctions }) };

        public ChildPartitionsOfThePartition WithoutTheNamespace(VariablePath namespacePath) =>
            childPartitions with { ByNamespacePath = childPartitions.ByNamespacePath.Remove(namespacePath) };

        public ChildPartitionsOfThePartition WithEveryChildOfTheNamespaceOnItsOwnGrain(VariablePath namespacePath) =>
            childPartitions with { NamespacesWhoseEveryChildRunsOnItsOwnGrain = childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Add(namespacePath) };

        public ChildPartitionsOfThePartition WithoutTheNamespacesAtOrBelow(IReadOnlyList<VariablePath> removedPaths) => new(
            childPartitions.ByNamespacePath.RemoveRange(childPartitions.ByNamespacePath.Keys.Where(path => path.IsAtOrBelowAnyOf(removedPaths))),
            childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Except(childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Where(path => path.IsAtOrBelowAnyOf(removedPaths))));

        public bool HoldsAChildPartitionOrAFlagAtOrBelow(IReadOnlyList<VariablePath> paths) =>
            childPartitions.ByNamespacePath.Keys.Any(path => path.IsAtOrBelowAnyOf(paths))
            || childPartitions.NamespacesWhoseEveryChildRunsOnItsOwnGrain.Any(path => path.IsAtOrBelowAnyOf(paths));

        public List<VariablePath> ChildPartitionsAtOrBelow(IReadOnlyList<VariablePath> paths) =>
            [.. childPartitions.ByNamespacePath.Keys.Where(childPartition => childPartition.IsAtOrBelowAnyOf(paths))];
    }

    public static IEnumerable<VariablePath> NamespacesWhoseGrainDiffersFrom(this ImmutableDictionary<VariablePath, ChildPartitionOfANamespace> childPartitions, ImmutableDictionary<VariablePath, ChildPartitionOfANamespace> before) =>
        childPartitions.Keys.Union(before.Keys).Where(path => childPartitions.HasOnItsOwnGrain(path) != before.HasOnItsOwnGrain(path));

    static bool HasOnItsOwnGrain(this ImmutableDictionary<VariablePath, ChildPartitionOfANamespace> childPartitions, VariablePath namespacePath) =>
        childPartitions.TryGetValue(namespacePath, out var child) && child.Value is ChildPartitionOnItsOwnGrain;

    static bool IsAtOrBelowAnyOf(this VariablePath path, IReadOnlyList<VariablePath> paths) => paths.Any(namespacePath => path.IsAtOrBelow(namespacePath));
}
