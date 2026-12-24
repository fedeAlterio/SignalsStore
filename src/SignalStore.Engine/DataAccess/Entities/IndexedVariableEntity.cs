namespace SignalStore.Engine.DataAccess.Entities;

public sealed class IndexedVariableEntity
{
    public const int MaximumPathLength = SpacePartitionEntity.MaximumNamespacePathLength;
    public const int MaximumTypeNameLength = 32;
    public const int MaximumKindLength = 16;

    public required Guid SpaceId { get; init; }

    public required string Path { get; init; }

    public required string OwnerNamespacePath { get; init; }

    public required string TypeName { get; init; }

    public required string Kind { get; init; }

    public required string SearchText { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
