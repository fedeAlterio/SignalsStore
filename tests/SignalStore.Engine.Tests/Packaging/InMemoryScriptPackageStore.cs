using SignalStore.Engine.DataAccess.Entities;
using SignalStore.Engine.DataAccess.Helpers;
using SignalStore.Engine.Scripting.Packaging;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;

namespace SignalStore.Engine.Tests.Packaging;

public sealed class InMemoryScriptPackageStore : IScriptPackageStore
{
    readonly Lock _gate = new();
    readonly Dictionary<Guid, List<ScriptPackageEntity>> _rowsBySpace = new();

    public Task WhenPackagesCanBeFound { get; set; } = Task.CompletedTask;

    public int SearchesOfAPackageCount { get; private set; }

    public int SavedPackagesCount { get; private set; }

    public int ReadPackagesCount { get; private set; }

    public IReadOnlyList<ComputedScriptPackage> ComputedPackagesOf(Guid spaceId) => AllPackagesOf(spaceId).ComputedPackages();

    public IReadOnlyList<EffectScriptPackage> EffectPackagesOf(Guid spaceId) => AllPackagesOf(spaceId).EffectPackages();

    public IReadOnlyList<FunctionCatalogScriptPackage> FunctionCatalogPackagesOf(Guid spaceId) => [.. AllPackagesOf(spaceId).Select(static package => package.Value).OfType<FunctionCatalogScriptPackage>()];

    public IReadOnlyList<ActionScriptPackage> ActionPackagesOf(Guid spaceId) => AllPackagesOf(spaceId).ActionPackages();

    public IReadOnlyList<SpaceScriptPackage> AllPackagesOf(Guid spaceId) => [.. RowsOf(spaceId).Select(static row => row.ToPackage())];

    public void Replace(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages) =>
        ChangeTheRowsOf(spaceId, _ => packages.Select(package => package.ToEntity(spaceId)));

    public void AddARow(ScriptPackageEntity row) =>
        ChangeTheRowsOf(row.SpaceId, rows => rows.Append(row));

    public ValueTask<IReadOnlyList<SpaceScriptPackage>> ReadThePackagesOf(Guid spaceId, ScriptPackageKind kind, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ReadAndCount(spaceId, row => row.ScriptKind == kind.ToString()));

    public async ValueTask<SpaceScriptPackage?> FindThePackage(Guid spaceId, Guid packageId, CancellationToken cancellationToken)
    {
        SearchesOfAPackageCount++;
        await WhenPackagesCanBeFound;
        var found = ReadAndCount(spaceId, row => row.Id == packageId);
        return found.Count == 0 ? default(SpaceScriptPackage?) : found[0];
    }

    public ValueTask SavePackages(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages, CancellationToken cancellationToken)
    {
        ChangeTheRowsOf(spaceId, rows => rows.Concat(NewRowsOf(spaceId, packages)));
        return ValueTask.CompletedTask;
    }

    public ValueTask SaveThePackageUnlessStored(Guid spaceId, SpaceScriptPackage package, CancellationToken cancellationToken)
    {
        ChangeTheRowsOf(spaceId, rows => rows.Any(row => row.Id == package.Id) ? rows : rows.Concat(NewRowsOf(spaceId, [package])));
        return ValueTask.CompletedTask;
    }

    public ValueTask DeletePackages(Guid spaceId, IReadOnlyCollection<Guid> packageIds, CancellationToken cancellationToken)
    {
        ChangeTheRowsOf(spaceId, rows => rows.Where(row => !packageIds.Contains(row.Id)));
        return ValueTask.CompletedTask;
    }

    public ValueTask DeleteTheOtherPackages(Guid spaceId, ScriptPackageKind kind, Guid keptPackageId, CancellationToken cancellationToken)
    {
        ChangeTheRowsOf(spaceId, rows => rows.Where(row => row.ScriptKind != kind.ToString() || row.Id == keptPackageId));
        return ValueTask.CompletedTask;
    }

    public ValueTask DeleteEveryPackageOf(Guid spaceId, CancellationToken cancellationToken)
    {
        ChangeTheRowsOf(spaceId, static _ => []);
        return ValueTask.CompletedTask;
    }

    IReadOnlyList<SpaceScriptPackage> ReadAndCount(Guid spaceId, Func<ScriptPackageEntity, bool> isRead)
    {
        lock (_gate)
        {
            IReadOnlyList<SpaceScriptPackage> packages = [.. RowsOf(spaceId).Where(isRead).Select(static row => row.ToPackage())];
            ReadPackagesCount += packages.Count;
            return packages;
        }
    }

    IReadOnlyList<ScriptPackageEntity> NewRowsOf(Guid spaceId, IReadOnlyList<SpaceScriptPackage> packages)
    {
        SavedPackagesCount += packages.Count;
        return [.. packages.Select(package => package.ToEntity(spaceId))];
    }

    void ChangeTheRowsOf(Guid spaceId, Func<IReadOnlyList<ScriptPackageEntity>, IEnumerable<ScriptPackageEntity>> change)
    {
        lock (_gate)
        {
            _rowsBySpace[spaceId] = [.. change(RowsOf(spaceId))];
        }
    }

    IReadOnlyList<ScriptPackageEntity> RowsOf(Guid spaceId)
    {
        lock (_gate)
        {
            return _rowsBySpace.TryGetValue(spaceId, out var rows) ? rows : [];
        }
    }
}
