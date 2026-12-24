using System.Collections.Immutable;
using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Contracts.Spaces.Partitions;

[GenerateSerializer]
public sealed record ChildPartitionRouting(
    [property: Id(0)] ImmutableHashSet<VariablePath> NamespacesOnTheirOwnGrain,
    [property: Id(1)] ImmutableHashSet<VariablePath> NamespacesWhoseEveryChildRunsOnItsOwnGrain)
{
    public static ChildPartitionRouting Empty { get; } = new([], []);

    public bool HasNoChildPartition => NamespacesOnTheirOwnGrain.IsEmpty && NamespacesWhoseEveryChildRunsOnItsOwnGrain.IsEmpty;
}
