using SignalStore.Contracts.Paths;
using SignalStore.Engine.Contracts.Paths.Helpers;
using SignalStore.Engine.Contracts.Metadata;
using SignalStore.Engine.Contracts.Spaces.Partitions;
using SignalStore.Engine.Contracts.Tree;

namespace SignalStore.Engine.Spaces.Partitions.Helpers;

public static class NamespaceCopiesFromTheParentHelpers
{
    public static int NamespacesCopiedFromTheParentCreatedByAnEffect(this SpacePartitionIdentity partition, IReadOnlyDictionary<VariablePath, NamespaceDefinition> namespacesByPath) => partition.Value switch
    {
        TheRootPartition => 0,
        TheNamespacePartition namespacePartition => namespacePartition.Path.Ancestors.Append(namespacePartition.Path).Count(path => IsACopyCreatedByAnEffect(namespacesByPath, path)),
        _ => throw new ArgumentOutOfRangeException(nameof(partition), "A partition identity always holds one of its cases.")
    };

    public static bool DefinesTheNamespace(this SpacePartitionIdentity partition, VariablePath path) => partition.Value switch
    {
        TheRootPartition => true,
        TheNamespacePartition namespacePartition => path.IsStrictlyBelow(namespacePartition.Path),
        _ => throw new ArgumentOutOfRangeException(nameof(partition), "A partition identity always holds one of its cases.")
    };

    static bool IsACopyCreatedByAnEffect(IReadOnlyDictionary<VariablePath, NamespaceDefinition> namespacesByPath, VariablePath path) =>
        namespacesByPath.TryGetValue(path, out var copy) && copy.Provenance.Value is CreatedByAnEffect;
}
