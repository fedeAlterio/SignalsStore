using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog.Abstractions;
using SignalStore.Engine.Spaces.Routing.Abstractions;

namespace SignalStore.Engine.Spaces.Catalog;

public sealed class SpaceCatalog(ISpaceRegistry registry, CachedSpaceIds cachedIds, ISignalStoreSpaces spaces, TimeProvider timeProvider, ILogger<SpaceCatalog> logger)
{
    public async ValueTask<RegisteredSpace> Create(SpaceName name, CancellationToken cancellationToken)
    {
        var space = new RegisteredSpace(Guid.NewGuid(), name, timeProvider.GetUtcNow());
        await registry.AddOrRejectAUsedName(space, cancellationToken);
        return space;
    }

    public ValueTask<IReadOnlyList<RegisteredSpace>> ListInNameOrder(CancellationToken cancellationToken) => registry.ListInNameOrder(cancellationToken);

    public async ValueTask<Guid> FindTheIdOrReject(SpaceName name, CancellationToken cancellationToken) =>
        await cachedIds.FindOrRead(name, registry.FindTheIdOf, cancellationToken) ?? throw new SpaceNotFoundException(name);

    public async ValueTask Delete(SpaceName name, CancellationToken cancellationToken)
    {
        var hiddenSpace = await registry.HideTheSpaceUntilItsDeletionIsFinished(name, timeProvider.GetUtcNow(), cancellationToken);
        cachedIds.ForgetEverySpace();
        foreach (var spaceId in hiddenSpace is { } hidden ? [hidden] : await FindTheUnfinishedDeletionsOrReject(name, cancellationToken))
        {
            await EmptyAndForget(spaceId);
        }
    }

    public async ValueTask FinishTheInterruptedDeletions(CancellationToken cancellationToken)
    {
        foreach (var spaceId in await registry.ListTheSpacesWhoseDeletionIsNotFinished(cancellationToken))
        {
            await FinishTheDeletionLoggingAFailure(spaceId);
        }
    }

    async ValueTask<IReadOnlyList<Guid>> FindTheUnfinishedDeletionsOrReject(SpaceName name, CancellationToken cancellationToken) =>
        await registry.ListTheUnfinishedDeletionsOf(name, cancellationToken) is { Count: > 0 } unfinished ? unfinished : throw new SpaceNotFoundException(name);

    async ValueTask FinishTheDeletionLoggingAFailure(Guid spaceId)
    {
        try
        {
            await EmptyAndForget(spaceId);
        }
        catch (Exception failure)
        {
            logger.LogError(failure, "The deletion of space {SpaceId} is still not finished: delete it again, or it is tried again at the next start of a server.", spaceId);
        }
    }

    async ValueTask EmptyAndForget(Guid spaceId)
    {
        await spaces.SpaceRoot(spaceId).RemoveEverything();
        await registry.ForgetTheDeletedSpace(spaceId, CancellationToken.None);
    }
}
