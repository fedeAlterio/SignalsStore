using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.AspNetCore.Mcp.Spaces.Helpers;

public static class SpaceRootHelpers
{
    public static async ValueTask<ISpaceGrain> FindTheRootOrReject(this ISignalStoreSpaces spaces, SpaceCatalog catalog, SpaceName space, CancellationToken cancellationToken) =>
        spaces.SpaceRoot(await catalog.FindTheIdOrReject(space, cancellationToken));
}
