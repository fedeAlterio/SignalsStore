using Microsoft.EntityFrameworkCore;
using SignalStore.Engine.DataAccess.Helpers;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.DataAccess;

public sealed class PostgresScriptPackageStore(IDbContextFactory<SignalStoreDbContext> databases) : IScriptPackageStore
{
    public async ValueTask<IReadOnlyList<SpaceScriptPackage>> ReadThePackagesOf(Guid spaceId, ScriptPackageKind kind, CancellationToken cancellationToken)
    {
        var scriptKind = kind.ToString();
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        var entities = await database.ScriptPackages.AsNoTracking().Where(package => package.SpaceId == spaceId && package.ScriptKind == scriptKind).ToListAsync(cancellationToken);
        return [.. entities.Select(static entity => entity.ToPackage())];
    }

    public async ValueTask<SpaceScriptPackage?> FindThePackage(Guid spaceId, Guid packageId, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        var entity = await database.ScriptPackages.AsNoTracking().FirstOrDefaultAsync(package => package.Id == packageId && package.SpaceId == spaceId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        return entity.ToPackage();
    }

    public async ValueTask SavePackages(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        database.ScriptPackages.AddRange(packages.Select(package => package.ToEntity(spaceId)));
        await database.SaveChangesAsync(cancellationToken);
    }

    public async ValueTask SaveThePackageUnlessStored(Guid spaceId, SpaceScriptPackage package, CancellationToken cancellationToken)
    {
        var packageId = package.Id;
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        if (await database.ScriptPackages.AnyAsync(stored => stored.Id == packageId, cancellationToken))
        {
            return;
        }

        var entity = package.ToEntity(spaceId);
        await database.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO script_packages (id, space_id, script_kind, fingerprint, image, scripts)
            VALUES ({entity.Id}, {entity.SpaceId}, {entity.ScriptKind}, {entity.Fingerprint}, {entity.Image}, {entity.PackagedScriptsJson}::jsonb)
            ON CONFLICT DO NOTHING
            """,
            cancellationToken);
    }

    public async ValueTask DeletePackages(Guid spaceId, IReadOnlyCollection<Guid> packageIds, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.ScriptPackages
            .Where(package => package.SpaceId == spaceId && packageIds.Contains(package.Id))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async ValueTask DeleteTheOtherPackages(Guid spaceId, ScriptPackageKind kind, Guid keptPackageId, CancellationToken cancellationToken)
    {
        var scriptKind = kind.ToString();
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.ScriptPackages
            .Where(package => package.SpaceId == spaceId && package.ScriptKind == scriptKind && package.Id != keptPackageId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async ValueTask DeleteEveryPackageOf(Guid spaceId, CancellationToken cancellationToken)
    {
        await using var database = await databases.CreateDbContextAsync(cancellationToken);
        await database.ScriptPackages.Where(package => package.SpaceId == spaceId).ExecuteDeleteAsync(cancellationToken);
    }
}
