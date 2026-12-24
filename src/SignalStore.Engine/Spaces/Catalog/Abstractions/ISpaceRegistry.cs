using SignalStore.Contracts.Spaces;

namespace SignalStore.Engine.Spaces.Catalog.Abstractions;

public interface ISpaceRegistry
{
    ValueTask AddOrRejectAUsedName(RegisteredSpace space, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<RegisteredSpace>> ListInNameOrder(CancellationToken cancellationToken);

    ValueTask<Guid?> FindTheIdOf(SpaceName name, CancellationToken cancellationToken);

    ValueTask<Guid?> HideTheSpaceUntilItsDeletionIsFinished(SpaceName name, DateTimeOffset requestedAt, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<Guid>> ListTheSpacesWhoseDeletionIsNotFinished(CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<Guid>> ListTheUnfinishedDeletionsOf(SpaceName name, CancellationToken cancellationToken);

    ValueTask ForgetTheDeletedSpace(Guid spaceId, CancellationToken cancellationToken);
}
