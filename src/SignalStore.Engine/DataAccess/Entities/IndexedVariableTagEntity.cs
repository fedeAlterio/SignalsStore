namespace SignalStore.Engine.DataAccess.Entities;

public sealed class IndexedVariableTagEntity
{
    public const int MaximumTagLength = 64;

    public required Guid SpaceId { get; init; }

    public required string Tag { get; init; }

    public required string Path { get; init; }
}
