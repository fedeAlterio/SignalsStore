namespace SignalStore.Engine.DataAccess.Entities;

public sealed class SpaceEntity
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? DeletionRequestedAt { get; init; }
}
