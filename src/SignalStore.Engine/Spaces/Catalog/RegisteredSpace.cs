using SignalStore.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Catalog;

public sealed record RegisteredSpace(Guid Id, SpaceName Name, DateTimeOffset CreatedAt);
