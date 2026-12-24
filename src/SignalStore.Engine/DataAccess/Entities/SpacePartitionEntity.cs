using SignalStore.Contracts.Paths;

namespace SignalStore.Engine.DataAccess.Entities;

public sealed class SpacePartitionEntity
{
    public const int MaximumNamespacePathLength = VariablePath.MaximumDepth * (VariablePath.MaximumSegmentLength + 1);

    public required Guid SpaceId { get; init; }

    public required string NamespacePath { get; init; }
}
