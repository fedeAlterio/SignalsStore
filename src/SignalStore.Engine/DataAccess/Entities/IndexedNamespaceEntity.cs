using SignalStore.Engine.Contracts.Metadata;

namespace SignalStore.Engine.DataAccess.Entities;

public sealed class IndexedNamespaceEntity
{
    public const int MaximumPathLength = SpacePartitionEntity.MaximumNamespacePathLength;
    public const int MaximumDescriptionLength = VariableMetadata.MaximumDescriptionLength;

    public required Guid SpaceId { get; init; }

    public required string Path { get; init; }

    public required string OwnerNamespacePath { get; init; }

    public required string Description { get; init; }

    public required string SearchText { get; init; }
}
