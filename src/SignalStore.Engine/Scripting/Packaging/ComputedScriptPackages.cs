using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using ComputedScriptPreparations = SignalStore.Engine.Scripting.Packaging.ScriptPreparationsReleasedUnlessHandedOut<SignalStore.Engine.Scripting.Compilation.ComputedScriptCompilationRequest, SignalStore.Engine.Scripting.Compilation.ComputedScriptCompilation>;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class ComputedScriptPackages(ComputedScriptCompiler compiler, ScriptPackageStoreToleratingFailures store, ILogger<ComputedScriptPackages> logger)
{
    public async ValueTask<ScriptPreparation<ComputedScriptCompilation>[]> PrepareTheScriptsOfTheActivation(Guid spaceId, IReadOnlyList<ComputedScriptCompilationRequest> requests, CancellationToken cancellationToken)
    {
        using var preparations = new ComputedScriptPreparations();
        var idsOfThePackagesNoScriptUses = await PrepareTheScriptsSavingTheirNewPackages(spaceId, requests, preparations, cancellationToken);
        await store.DeleteThePackages(spaceId, idsOfThePackagesNoScriptUses, cancellationToken);
        return preparations.HandOutInRequestOrder(requests);
    }

    public async ValueTask<ScriptPreparation<ComputedScriptCompilation>[]> PrepareTheScriptsOfAChange(Guid spaceId, IReadOnlyList<ComputedScriptCompilationRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count == 0)
        {
            return [];
        }

        using var preparations = new ComputedScriptPreparations();
        await PrepareTheScriptsSavingTheirNewPackages(spaceId, requests, preparations, cancellationToken);
        return preparations.HandOutInRequestOrder(requests);
    }

    public bool CompilesWithoutError(ComputedScriptCompilationRequest request) =>
        ScriptPreparationHelpers.CompilesWithoutError(() => compiler.Compile(request));

    async ValueTask<List<Guid>> PrepareTheScriptsSavingTheirNewPackages(Guid spaceId, IReadOnlyList<ComputedScriptCompilationRequest> requests, ComputedScriptPreparations preparations, CancellationToken cancellationToken)
    {
        LeaseTheOnesAlreadyCompiled(requests, preparations);
        var storedPackages = (await store.ReadThePackagesOrNone(spaceId, ScriptPackageKind.Computed, cancellationToken)).ComputedPackages();
        var packagesStillInUse = AdoptTheStoredPackagesOfThisBuild(storedPackages, requests, preparations);
        var newPackages = PackageTheMissingOnesIsolatingFailures(RequestsNoKeptPackageCovers(requests, storedPackages, packagesStillInUse), preparations);
        await store.SaveThePackages(spaceId, [.. newPackages.Select(static package => (SpaceScriptPackage)package)], cancellationToken);
        return [.. storedPackages.Where(package => !packagesStillInUse.Contains(package.Id)).Select(static package => package.Id)];
    }

    void LeaseTheOnesAlreadyCompiled(IReadOnlyList<ComputedScriptCompilationRequest> requests, ComputedScriptPreparations preparations)
    {
        foreach (var request in requests.Distinct())
        {
            if (compiler.TryLeaseTheCompiled(request) is { } lease)
            {
                preparations.Add(request, new PreparedScript<ComputedScriptCompilation>(lease));
            }
        }
    }

    List<Guid> AdoptTheStoredPackagesOfThisBuild(List<ComputedScriptPackage> storedPackages, IReadOnlyList<ComputedScriptCompilationRequest> requests, ComputedScriptPreparations preparations)
    {
        var requestsByRequestKey = requests.Distinct().ToDictionary(request => request.RequestKey());
        var packagesStillInUse = new List<Guid>();
        foreach (var package in storedPackages.Where(package => package.Fingerprint == ScriptPackageFingerprintHelpers.FingerprintOfThisBuild))
        {
            if (package.Scripts.Any(script => requestsByRequestKey.ContainsKey(script.RequestKey)) && TryAdoptTheMissingScriptsOf(package, requestsByRequestKey, preparations))
            {
                packagesStillInUse.Add(package.Id);
            }
        }

        return packagesStillInUse;
    }

    bool TryAdoptTheMissingScriptsOf(ComputedScriptPackage package, Dictionary<string, ComputedScriptCompilationRequest> requestsByRequestKey, ComputedScriptPreparations preparations)
    {
        var missingScripts = package.Scripts.Where(script => requestsByRequestKey.TryGetValue(script.RequestKey, out var request) && !preparations.HasAPreparationFor(request)).ToList();
        if (missingScripts.Count == 0)
        {
            return true;
        }

        try
        {
            AdoptTheCompilations(missingScripts.Select(script => requestsByRequestKey[script.RequestKey]).ToList(), ComputedScriptPackaging.Load(package, missingScripts), preparations);
            return true;
        }
        catch (Exception failure) when (failure is not OutOfMemoryException)
        {
            logger.LogWarning(failure, "The compiled script package {PackageId} no longer loads; its scripts are compiled again.", package.Id);
            return false;
        }
    }

    List<ComputedScriptPackage> PackageTheMissingOnesIsolatingFailures(List<ComputedScriptCompilationRequest> missingRequests, ComputedScriptPreparations preparations)
    {
        var newPackages = new List<ComputedScriptPackage>();
        PackageTogetherSplittingInHalvesOnFailure(missingRequests, preparations, newPackages);
        return newPackages;
    }

    void PackageTogetherSplittingInHalvesOnFailure(List<ComputedScriptCompilationRequest> requests, ComputedScriptPreparations preparations, List<ComputedScriptPackage> newPackages)
    {
        if (requests.Count == 0)
        {
            return;
        }

        try
        {
            var package = ComputedScriptPackaging.PackageTogether(requests);
            AdoptTheScriptsNotPreparedYet(package, requests, preparations);
            newPackages.Add(package);
        }
        catch (SignalStoreValidationException rejection) when (requests.Count == 1)
        {
            if (!preparations.HasAPreparationFor(requests[0]))
            {
                preparations.Add(requests[0], new ScriptThatDoesNotCompile(rejection.Message));
            }
        }
        catch (SignalStoreValidationException)
        {
            var half = requests.Count / 2;
            PackageTogetherSplittingInHalvesOnFailure(requests[..half], preparations, newPackages);
            PackageTogetherSplittingInHalvesOnFailure(requests[half..], preparations, newPackages);
        }
    }

    void AdoptTheScriptsNotPreparedYet(ComputedScriptPackage package, List<ComputedScriptCompilationRequest> requests, ComputedScriptPreparations preparations)
    {
        var requestsNotPreparedYet = requests.Where(request => !preparations.HasAPreparationFor(request)).ToList();
        if (requestsNotPreparedYet.Count == 0)
        {
            return;
        }

        var scriptsByRequestKey = package.Scripts.ToDictionary(script => script.RequestKey);
        var scriptsNotPreparedYet = requestsNotPreparedYet.Select(request => scriptsByRequestKey[request.RequestKey()]).ToList();
        AdoptTheCompilations(requestsNotPreparedYet, ComputedScriptPackaging.Load(package, scriptsNotPreparedYet), preparations);
    }

    void AdoptTheCompilations(List<ComputedScriptCompilationRequest> requests, ComputedScriptCompilation[] compilations, ComputedScriptPreparations preparations)
    {
        for (var index = 0; index < requests.Count; index++)
        {
            preparations.Add(requests[index], new PreparedScript<ComputedScriptCompilation>(compiler.AdoptTheCompiled(requests[index], compilations[index])));
        }
    }

    static List<ComputedScriptCompilationRequest> RequestsNoKeptPackageCovers(IReadOnlyList<ComputedScriptCompilationRequest> requests, List<ComputedScriptPackage> storedPackages, List<Guid> keptPackageIds)
    {
        var coveredRequestKeys = storedPackages.Where(package => keptPackageIds.Contains(package.Id)).SelectMany(package => package.Scripts).Select(script => script.RequestKey).ToHashSet();
        return [.. requests.Distinct().Where(request => !coveredRequestKeys.Contains(request.RequestKey()))];
    }
}
