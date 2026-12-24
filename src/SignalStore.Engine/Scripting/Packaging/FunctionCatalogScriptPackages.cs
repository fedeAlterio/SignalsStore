using Microsoft.Extensions.Logging;
using ScriptFoundry;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class FunctionCatalogScriptPackages(SpaceFunctionCatalogCompiler compiler, ScriptPackageStoreToleratingFailures store, ILogger<FunctionCatalogScriptPackages> logger)
{
    readonly AsynchronousWorkSharedByKey<Guid> _preparationsByPackageId = new();

    public async ValueTask<Lease<CompiledSpaceFunctionCatalog>> PrepareTheCatalogSharedByTheSpace(Guid spaceId, IReadOnlyList<SpaceFunctionDefinition> functions, CancellationToken cancellationToken)
    {
        if (functions.Count == 0)
        {
            return SpaceFunctionCatalogCompiler.LeaseOfTheEmptyCatalog();
        }

        var functionsInNameOrder = SpaceFunctionCatalogCompiler.FunctionsInNameOrder(functions);
        var packageId = functionsInNameOrder.IdOfTheCatalogPackageOf(spaceId);
        await _preparationsByPackageId.RunOrJoinTheRunning(packageId, () => MakeSureTheCatalogIsCompiledAndStored(spaceId, packageId, functionsInNameOrder), cancellationToken);
        return Compile(functionsInNameOrder);
    }

    public ValueTask DeleteThePackagesOfOtherFunctions(Guid spaceId, IReadOnlyList<SpaceFunctionDefinition> functionsInUse, CancellationToken cancellationToken) =>
        store.DeleteTheOtherPackages(spaceId, ScriptPackageKind.FunctionCatalog, SpaceFunctionCatalogCompiler.FunctionsInNameOrder(functionsInUse).IdOfTheCatalogPackageOf(spaceId), cancellationToken);

    async Task MakeSureTheCatalogIsCompiledAndStored(Guid spaceId, Guid packageId, ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder)
    {
        using var alreadyCompiled = compiler.TryLeaseTheCompiled(functionsInNameOrder);
        if (alreadyCompiled is null && await LoadsFromItsStoredPackage(spaceId, packageId, functionsInNameOrder))
        {
            return;
        }

        using var catalog = Compile(functionsInNameOrder);
        await store.SaveThePackageUnlessStored(spaceId, catalog.Value.PackageSharedByEveryGrain with { Id = packageId }, CancellationToken.None);
    }

    async ValueTask<bool> LoadsFromItsStoredPackage(Guid spaceId, Guid packageId, ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder)
    {
        if (await store.FindThePackageOrNone(spaceId, packageId, CancellationToken.None) is not { Value: FunctionCatalogScriptPackage package })
        {
            return false;
        }

        try
        {
            using var loaded = compiler.AdoptTheCompiled(functionsInNameOrder, Load(package, functionsInNameOrder));
            return true;
        }
        catch (Exception failure) when (failure is not OutOfMemoryException)
        {
            logger.LogWarning(failure, "The compiled function catalog {PackageId} of space {SpaceId} no longer loads; it is compiled again.", packageId, spaceId);
            await store.DeleteThePackages(spaceId, [packageId], CancellationToken.None);
            return false;
        }
    }

    Lease<CompiledSpaceFunctionCatalog> Compile(ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder) =>
        compiler.CompileOnce(functionsInNameOrder, () => CompileKeepingThePackage(functionsInNameOrder));

    static CompiledSpaceFunctionCatalog Load(FunctionCatalogScriptPackage package, ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder) =>
        LoadedScriptPackageHelpers.LoadAndCreate(package.Image, loadedPackage => SpaceFunctionCatalogCompilation.LoadFrom(loadedPackage, functionsInNameOrder, package.Catalog.Functions).KeepingItsPackage(package));

    static CompiledSpaceFunctionCatalog CompileKeepingThePackage(ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder)
    {
        var (catalog, image, packagedFunctions) = SpaceFunctionCatalogCompilation.CompileTogether(functionsInNameOrder, static (schemas, batch) => ScriptPackage.Export(schemas, batch));
        return catalog.KeepingItsPackage(new FunctionCatalogScriptPackage(Guid.NewGuid(), ScriptPackageFingerprintHelpers.FingerprintOfThisBuild, image, new PackagedFunctionCatalog(packagedFunctions)));
    }
}
