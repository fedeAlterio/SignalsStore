using SignalStore.Engine.Spaces.Catalog;
using SignalStore.HttpContracts.Spaces.Dtos;

namespace SignalStore.AspNetCore.Spaces.Helpers;

public static class SpaceJsonHelpers
{
    public static SpaceJson ToJson(this RegisteredSpace space) => new(space.Name, space.CreatedAt);

    public static SpacesJson ToJson(this IReadOnlyList<RegisteredSpace> spaces) => new([.. spaces.Select(static space => space.ToJson())]);
}
