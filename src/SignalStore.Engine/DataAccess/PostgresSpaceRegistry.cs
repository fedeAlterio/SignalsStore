using Microsoft.EntityFrameworkCore;
using Npgsql;
using SignalStore.Contracts.Spaces;
using SignalStore.Engine.DataAccess.Entities;
using SignalStore.Engine.Spaces.Catalog;
using SignalStore.Engine.Spaces.Catalog.Abstractions;

namespace SignalStore.Engine.DataAccess;

public sealed class PostgresSpaceRegistry(IDbContextFactory<SignalStoreDbContext> databases) : ISpaceRegistry
{
    public const string DeletedSpaceChannel = "signalstore_space_deleted";

    public async ValueTask AddOrRejectAUsedName(RegisteredSpace space, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        database.Spaces.Add(new SpaceEntity { Id = space.Id, Name = space.Name.Text, CreatedAt = space.CreatedAt });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException failure) when (failure.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new SpaceNameAlreadyUsedException(space.Name);
        }
    }

    public async ValueTask<IReadOnlyList<RegisteredSpace>> ListInNameOrder(CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        var spaces = await SpacesNotBeingDeleted(database).OrderBy(static space => space.Name).ToListAsync(cancellationToken);
        return [.. spaces.Select(static space => new RegisteredSpace(space.Id, SpaceName.ParseOrThrow(space.Name), space.CreatedAt))];
    }

    public async ValueTask<Guid?> FindTheIdOf(SpaceName name, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        return await SpacesNotBeingDeleted(database).Where(space => space.Name == name.Text).Select(static space => (Guid?)space.Id).FirstOrDefaultAsync(cancellationToken);
    }

    public async ValueTask<Guid?> HideTheSpaceUntilItsDeletionIsFinished(SpaceName name, DateTimeOffset requestedAt, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var hiddenSpaces = await database.Database
            .SqlQuery<Guid>($"UPDATE spaces SET deletion_requested_at = {requestedAt} WHERE name = {name.Text} AND deletion_requested_at IS NULL RETURNING id")
            .ToListAsync(cancellationToken);
        await database.Database.ExecuteSqlAsync($"SELECT pg_notify({DeletedSpaceChannel}, '')", cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return hiddenSpaces.Count == 0 ? null : hiddenSpaces[0];
    }

    public async ValueTask<IReadOnlyList<Guid>> ListTheSpacesWhoseDeletionIsNotFinished(CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        return await database.Spaces.AsNoTracking().Where(static space => space.DeletionRequestedAt != null).Select(static space => space.Id).ToListAsync(cancellationToken);
    }

    public async ValueTask<IReadOnlyList<Guid>> ListTheUnfinishedDeletionsOf(SpaceName name, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        return await database.Spaces.AsNoTracking().Where(space => space.Name == name.Text && space.DeletionRequestedAt != null).Select(static space => space.Id).ToListAsync(cancellationToken);
    }

    public async ValueTask ForgetTheDeletedSpace(Guid spaceId, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.SpacePartitions.Where(partition => partition.SpaceId == spaceId).ExecuteDeleteAsync(cancellationToken);
        await database.IndexedVariables.Where(variable => variable.SpaceId == spaceId).ExecuteDeleteAsync(cancellationToken);
        await database.IndexedNamespaces.Where(indexed => indexed.SpaceId == spaceId).ExecuteDeleteAsync(cancellationToken);
        await database.ScriptPackages.Where(package => package.SpaceId == spaceId).ExecuteDeleteAsync(cancellationToken);
        await database.Spaces.Where(space => space.Id == spaceId && space.DeletionRequestedAt != null).ExecuteDeleteAsync(cancellationToken);
    }

    static IQueryable<SpaceEntity> SpacesNotBeingDeleted(SignalStoreDbContext database) =>
        database.Spaces.AsNoTracking().Where(static space => space.DeletionRequestedAt == null);
}
