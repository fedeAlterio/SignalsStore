using SignalStore.Contracts.Spaces;

namespace SignalStore.HttpContracts.Spaces.Dtos;

public sealed record SpaceJson(SpaceName Name, DateTimeOffset CreatedAt);

public sealed record NewSpaceJson(SpaceName Name);

public sealed record SpacesJson(IReadOnlyList<SpaceJson> Spaces);
