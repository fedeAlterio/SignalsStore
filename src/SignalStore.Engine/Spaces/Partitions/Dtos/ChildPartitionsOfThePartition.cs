using System.Collections.Immutable;
using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.Partitions.Dtos;

[GenerateSerializer]
public sealed record ChildPartitionsOfThePartition(
    [property: Id(0)] ImmutableDictionary<VariablePath, ChildPartitionOfANamespace> ByNamespacePath,
    [property: Id(1)] ImmutableHashSet<VariablePath> NamespacesWhoseEveryChildRunsOnItsOwnGrain)
{
    public static ChildPartitionsOfThePartition None { get; } = new(ImmutableDictionary<VariablePath, ChildPartitionOfANamespace>.Empty, []);
}
