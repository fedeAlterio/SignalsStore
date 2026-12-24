using ScriptFoundry;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Compilation.Schemas;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Packaging;

public static class ComputedScriptPackaging
{
    public static ComputedScriptPackage PackageTogether(IReadOnlyList<ComputedScriptCompilationRequest> requests)
    {
        using var schemasOfThisPackageOnly = new ReusableComputedScriptSchemas(capacity: 0);
        var schemas = ComputedScriptSchemasOfABatch.PlanFor(requests, schemasOfThisPackageOnly);
        CompiledScriptBatch? batch = null;
        try
        {
            batch = ComputedScriptBatchCompilation.CompileBatch(requests, schemas);
            var scripts = PackagedScriptsOf(requests, batch, schemas);
            return new ComputedScriptPackage(Guid.NewGuid(), ScriptPackageFingerprintHelpers.FingerprintOfThisBuild, ScriptPackage.Export(schemas.DistinctSchemas, batch), scripts);
        }
        catch (Exception failure) when (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
        {
            throw failure.ToScriptRejection();
        }
        finally
        {
            batch?.Dispose();
            schemas.Abandoned();
        }
    }

    public static ComputedScriptCompilation[] Load(ComputedScriptPackage package, IReadOnlyList<PackagedComputedScript> scripts) =>
        LoadedScriptPackageHelpers.LoadAndCreate(package.Image, loadedPackage =>
        {
            var compiledCode = new ReferenceCountedDisposable(loadedPackage, scripts.Count);
            return scripts.Select(script => CompilationOfThePackagedScript(loadedPackage, script, compiledCode)).ToArray();
        });

    static ComputedScriptCompilation CompilationOfThePackagedScript(LoadedScriptPackage loadedPackage, PackagedComputedScript script, ReferenceCountedDisposable compiledCode) =>
        new(compiledCode, loadedPackage.CreateHostInvoker<Func<SpaceScriptContext, object?, object?>>(script.DeclarationName), script.InputIndexesBySchemaSlot, script.Facts.ToFacts());

    static PackagedComputedScript[] PackagedScriptsOf(IReadOnlyList<ComputedScriptCompilationRequest> requests, CompiledScriptBatch batch, ComputedScriptSchemasOfABatch schemas)
    {
        var analysesByDeclarationName = batch.Analyses;
        return [.. requests.Select((request, index) => PackagedScriptAt(ComputedScriptBatchCompilation.DeclarationName(index), request, analysesByDeclarationName, schemas.SchemaOf(index)))];
    }

    static PackagedComputedScript PackagedScriptAt(string declarationName, ComputedScriptCompilationRequest request, IReadOnlyDictionary<string, ScriptAnalysis> analysesByDeclarationName, SharedComputedScriptSchema schema) =>
        new(
            request.RequestKey(),
            declarationName,
            schema.Inputs.InputIndexesBySchemaSlotOf(request),
            ComputedScriptBatchCompilation.FactsOfAScriptThatReadsOnlyItsDependencies(request, analysesByDeclarationName[declarationName], schema.Schema).ToPackagedFacts());
}
