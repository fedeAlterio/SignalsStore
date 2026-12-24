using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class FailingScriptPackageStore : IScriptPackageStore
{
    public ValueTask<IReadOnlyList<SpaceScriptPackage>> ReadThePackagesOf(Guid spaceId, ScriptPackageKind kind, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");

    public ValueTask<SpaceScriptPackage?> FindThePackage(Guid spaceId, Guid packageId, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");

    public ValueTask SaveThePackageUnlessStored(Guid spaceId, SpaceScriptPackage package, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");

    public ValueTask DeleteTheOtherPackages(Guid spaceId, ScriptPackageKind kind, Guid keptPackageId, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");

    public ValueTask SavePackages(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");

    public ValueTask DeletePackages(Guid spaceId, IReadOnlyCollection<Guid> packageIds, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");

    public ValueTask DeleteEveryPackageOf(Guid spaceId, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The database is unreachable.");
}
