using Microsoft.Extensions.Logging;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class ScriptPackageStoreToleratingFailures(IScriptPackageStore store, ILogger<ScriptPackageStoreToleratingFailures> logger)
{
    public async ValueTask<IReadOnlyList<SpaceScriptPackage>> ReadThePackagesOrNone(Guid spaceId, ScriptPackageKind kind, CancellationToken cancellationToken)
    {
        try
        {
            var packages = await store.ReadThePackagesOf(spaceId, kind, cancellationToken);
            await DeleteTheUnreadablePackages(spaceId, packages, cancellationToken);
            return packages;
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Reading the compiled script packages of space {SpaceId} failed; its scripts are compiled again.", spaceId);
            return [];
        }
    }

    public async ValueTask<SpaceScriptPackage?> FindThePackageOrNone(Guid spaceId, Guid packageId, CancellationToken cancellationToken)
    {
        try
        {
            var package = await store.FindThePackage(spaceId, packageId, cancellationToken);
            if (package.HasValue)
            {
                await DeleteTheUnreadablePackages(spaceId, [package.Value], cancellationToken);
            }

            return package;
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Reading the compiled script package {PackageId} of space {SpaceId} failed; its scripts are compiled again.", packageId, spaceId);
            return null;
        }
    }

    public async ValueTask SaveThePackages(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages, CancellationToken cancellationToken)
    {
        if (packages.Count == 0)
        {
            return;
        }

        try
        {
            await store.SavePackages(spaceId, packages, cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Saving the compiled script packages of space {SpaceId} failed; they are compiled again on its next activation.", spaceId);
        }
    }

    public async ValueTask SaveThePackageUnlessStored(Guid spaceId, SpaceScriptPackage package, CancellationToken cancellationToken)
    {
        try
        {
            await store.SaveThePackageUnlessStored(spaceId, package, cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Saving the compiled script package {PackageId} of space {SpaceId} failed; it is compiled again on a later activation.", package.Id, spaceId);
        }
    }

    public async ValueTask DeleteThePackages(Guid spaceId, IReadOnlyCollection<Guid> packageIds, CancellationToken cancellationToken)
    {
        if (packageIds.Count == 0)
        {
            return;
        }

        try
        {
            await store.DeletePackages(spaceId, packageIds, cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Deleting the unused compiled script packages of space {SpaceId} failed; they are deleted on a later activation.", spaceId);
        }
    }

    public async ValueTask DeleteTheOtherPackages(Guid spaceId, ScriptPackageKind kind, Guid keptPackageId, CancellationToken cancellationToken)
    {
        try
        {
            await store.DeleteTheOtherPackages(spaceId, kind, keptPackageId, cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Deleting the unused compiled script packages of space {SpaceId} failed; they are deleted on a later activation.", spaceId);
        }
    }

    public async ValueTask DeleteEveryPackageOf(Guid spaceId, CancellationToken cancellationToken)
    {
        try
        {
            await store.DeleteEveryPackageOf(spaceId, cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            logger.LogWarning(failure, "Deleting every compiled script package of the removed grain {SpaceKey} failed; they stay in the store.", spaceId);
        }
    }

    async ValueTask DeleteTheUnreadablePackages(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages, CancellationToken cancellationToken)
    {
        var unreadablePackages = packages.Select(static package => package.Value).OfType<UnreadableScriptPackage>().ToList();
        foreach (var unreadable in unreadablePackages)
        {
            logger.LogWarning("The compiled script package {PackageId} of space {SpaceId} cannot be read and is deleted: {Reason}", unreadable.Id, spaceId, unreadable.Reason);
        }

        await DeleteThePackages(spaceId, [.. unreadablePackages.Select(static unreadable => unreadable.Id)], cancellationToken);
    }
}
