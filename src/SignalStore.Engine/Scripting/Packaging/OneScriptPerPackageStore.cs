using Microsoft.Extensions.Logging;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Packaging.Abstractions;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class OneScriptPerPackageStore<TRequest, TCompilation, TPackage>(
    IScriptKindPackagedOneScriptAtATime<TRequest, TCompilation, TPackage> scriptKind,
    ScriptPackageStoreToleratingFailures store,
    ILogger logger)
    where TRequest : notnull
    where TCompilation : class, IDisposable
{
    public async ValueTask<ScriptPreparation<TCompilation>[]> PrepareTheScriptsOfTheActivation(Guid spaceId, IReadOnlyList<TRequest> requests, CancellationToken cancellationToken)
    {
        using var preparations = new ScriptPreparationsReleasedUnlessHandedOut<TRequest, TCompilation>();
        var packagesOfTheSpace = await PrepareTheScriptsSavingTheirNewPackages(spaceId, requests, preparations, cancellationToken);
        await store.DeleteThePackages(spaceId, packagesOfTheSpace.IdsOfThePackagesNoScriptUses(), cancellationToken);
        return preparations.HandOutInRequestOrder(requests);
    }

    public async ValueTask<ScriptPreparation<TCompilation>[]> PrepareTheScriptsOfAChange(Guid spaceId, IReadOnlyList<TRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count == 0)
        {
            return [];
        }

        using var preparations = new ScriptPreparationsReleasedUnlessHandedOut<TRequest, TCompilation>();
        await PrepareTheScriptsSavingTheirNewPackages(spaceId, requests, preparations, cancellationToken);
        return preparations.HandOutInRequestOrder(requests);
    }

    public bool CompilesWithoutError(TRequest request) =>
        ScriptPreparationHelpers.CompilesWithoutError(() => scriptKind.Compile(request));

    async ValueTask<OneScriptPerPackageOfASpace<TRequest, TCompilation, TPackage>> PrepareTheScriptsSavingTheirNewPackages(
        Guid spaceId,
        IReadOnlyList<TRequest> requests,
        ScriptPreparationsReleasedUnlessHandedOut<TRequest, TCompilation> preparations,
        CancellationToken cancellationToken)
    {
        var storedPackages = scriptKind.PackagesOfThisKind(await store.ReadThePackagesOrNone(spaceId, scriptKind.Kind, cancellationToken));
        var packagesOfTheSpace = new OneScriptPerPackageOfASpace<TRequest, TCompilation, TPackage>(storedPackages, scriptKind, logger);
        foreach (var request in requests.Distinct())
        {
            preparations.Add(request, packagesOfTheSpace.PrepareFromItsPackageOrPackageIt(request));
        }

        await store.SaveThePackages(spaceId, [.. packagesOfTheSpace.NewPackages.Select(scriptKind.ToSpaceScriptPackage)], cancellationToken);
        return packagesOfTheSpace;
    }
}
