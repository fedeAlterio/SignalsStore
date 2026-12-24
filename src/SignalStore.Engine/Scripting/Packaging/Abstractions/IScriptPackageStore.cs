using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Scripting.Packaging.Abstractions;

public interface IScriptPackageStore
{
    ValueTask<IReadOnlyList<SpaceScriptPackage>> ReadThePackagesOf(Guid spaceId, ScriptPackageKind kind, CancellationToken cancellationToken);

    ValueTask<SpaceScriptPackage?> FindThePackage(Guid spaceId, Guid packageId, CancellationToken cancellationToken);

    ValueTask SavePackages(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages, CancellationToken cancellationToken);

    ValueTask SaveThePackageUnlessStored(Guid spaceId, SpaceScriptPackage package, CancellationToken cancellationToken);

    ValueTask DeletePackages(Guid spaceId, IReadOnlyCollection<Guid> packageIds, CancellationToken cancellationToken);

    ValueTask DeleteTheOtherPackages(Guid spaceId, ScriptPackageKind kind, Guid keptPackageId, CancellationToken cancellationToken);

    ValueTask DeleteEveryPackageOf(Guid spaceId, CancellationToken cancellationToken);
}
