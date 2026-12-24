using Microsoft.Extensions.Logging;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class OneScriptPerPackageOfASpace<TRequest, TCompilation, TPackage>(
    IReadOnlyList<TPackage> storedPackages,
    IScriptKindPackagedOneScriptAtATime<TRequest, TCompilation, TPackage> scriptKind,
    ILogger logger)
    where TRequest : notnull
    where TCompilation : class, IDisposable
{
    readonly Dictionary<string, TPackage> _packagesOfThisBuildByRequestKey = storedPackages
        .Where(package => scriptKind.FingerprintOf(package) == ScriptPackageFingerprintHelpers.FingerprintOfThisBuild)
        .DistinctBy(scriptKind.RequestKeyStoredIn)
        .ToDictionary(scriptKind.RequestKeyStoredIn);
    readonly HashSet<Guid> _idsOfThePackagesInUse = [];
    readonly List<TPackage> _newPackages = [];

    public IReadOnlyList<TPackage> NewPackages => _newPackages;

    public ScriptPreparation<TCompilation> PrepareFromItsPackageOrPackageIt(TRequest request)
    {
        var alreadyCompiled = scriptKind.TryLeaseTheCompiled(request);
        if (_packagesOfThisBuildByRequestKey.TryGetValue(scriptKind.RequestKeyOf(request), out var storedPackage) && (alreadyCompiled ?? LeaseFromTheStoredPackageOrNone(request, storedPackage)) is { } compilation)
        {
            _idsOfThePackagesInUse.Add(scriptKind.IdOf(storedPackage));
            return new PreparedScript<TCompilation>(compilation);
        }

        return PackageIt(request, alreadyCompiled);
    }

    public Guid[] IdsOfThePackagesNoScriptUses() =>
        [.. storedPackages.Select(scriptKind.IdOf).Where(id => !_idsOfThePackagesInUse.Contains(id))];

    Lease<TCompilation>? LeaseFromTheStoredPackageOrNone(TRequest request, TPackage storedPackage)
    {
        try
        {
            return scriptKind.AdoptTheCompiled(request, scriptKind.Load(storedPackage, request));
        }
        catch (Exception failure) when (failure is not OutOfMemoryException)
        {
            logger.LogWarning(failure, "The compiled script package {PackageId} no longer loads; its script is compiled again.", scriptKind.IdOf(storedPackage));
            return null;
        }
    }

    ScriptPreparation<TCompilation> PackageIt(TRequest request, Lease<TCompilation>? alreadyCompiled)
    {
        using var releasedOncePackaged = alreadyCompiled;
        try
        {
            var (package, compilation) = scriptKind.PackageAndCompile(request);
            _newPackages.Add(package);
            return new PreparedScript<TCompilation>(compilation);
        }
        catch (SignalStoreValidationException rejection)
        {
            return new ScriptThatDoesNotCompile(rejection.Message);
        }
    }
}
