using SignalStore.Contracts.Spaces;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Catalog.Abstractions;

namespace SignalStore.Engine.Tests.Catalog;

public sealed class InMemorySpaceRegistry : ISpaceRegistry
{
    readonly Lock _changes = new();
    readonly Dictionary<Guid, RegisteredSpace> _spaces = [];
    readonly HashSet<Guid> _spacesBeingDeleted = [];

    public ValueTask AddOrRejectAUsedName(RegisteredSpace space, CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            if (SpacesNotBeingDeleted.Any(existing => existing.Name == space.Name))
            {
                throw new SpaceNameAlreadyUsedException(space.Name);
            }

            _spaces.Add(space.Id, space);
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<RegisteredSpace>> ListInNameOrder(CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            return ValueTask.FromResult<IReadOnlyList<RegisteredSpace>>([.. SpacesNotBeingDeleted.OrderBy(static space => space.Name.Text, StringComparer.Ordinal)]);
        }
    }

    public ValueTask<Guid?> FindTheIdOf(SpaceName name, CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            return ValueTask.FromResult(SpacesNotBeingDeleted.FirstOrDefault(space => space.Name == name)?.Id);
        }
    }

    public ValueTask<Guid?> HideTheSpaceUntilItsDeletionIsFinished(SpaceName name, DateTimeOffset requestedAt, CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            var spaceId = SpacesNotBeingDeleted.FirstOrDefault(space => space.Name == name)?.Id;
            if (spaceId is { } hidden)
            {
                _spacesBeingDeleted.Add(hidden);
            }

            return ValueTask.FromResult(spaceId);
        }
    }

    public ValueTask<IReadOnlyList<Guid>> ListTheSpacesWhoseDeletionIsNotFinished(CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            return ValueTask.FromResult<IReadOnlyList<Guid>>([.. _spacesBeingDeleted]);
        }
    }

    public ValueTask<IReadOnlyList<Guid>> ListTheUnfinishedDeletionsOf(SpaceName name, CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            return ValueTask.FromResult<IReadOnlyList<Guid>>([.. _spacesBeingDeleted.Where(id => _spaces[id].Name == name)]);
        }
    }

    public ValueTask ForgetTheDeletedSpace(Guid spaceId, CancellationToken cancellationToken)
    {
        lock (_changes)
        {
            _spaces.Remove(spaceId);
            _spacesBeingDeleted.Remove(spaceId);
        }

        return ValueTask.CompletedTask;
    }

    IEnumerable<RegisteredSpace> SpacesNotBeingDeleted => _spaces.Values.Where(space => !_spacesBeingDeleted.Contains(space.Id));
}
