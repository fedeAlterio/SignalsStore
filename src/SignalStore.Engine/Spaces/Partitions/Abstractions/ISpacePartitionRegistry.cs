using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.Spaces.Partitions.Abstractions;

public interface ISpacePartitionRegistry
{
    ValueTask RegisterPartitions(Guid spaceId, IReadOnlyList<VariablePath> namespacePaths, CancellationToken cancellationToken);

    ValueTask UnregisterPartitions(Guid spaceId, IReadOnlyList<VariablePath> namespacePaths, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<VariablePath>> ListPartitionsOf(Guid spaceId, CancellationToken cancellationToken);
}
