using ScriptFoundry;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;

namespace SignalStore.Engine.Scripting.Packaging;

public static class EffectScriptPackaging
{
    public static EffectScriptPackagedAndCompiled PackageAndCompile(EffectScriptCompilationRequest request)
    {
        var (compilation, image) = EffectScriptCompiler.CompileWithItsOwnSchema(request, static (schema, batch) => ScriptPackage.Export([schema], batch));
        var package = new EffectScriptPackage(Guid.NewGuid(), ScriptPackageFingerprintHelpers.FingerprintOfThisBuild, image, new PackagedEffectScript(request.RequestKey(), compilation.IsAsync, compilation.Facts.CheckedPaths.ToPackagedPaths()));
        return new EffectScriptPackagedAndCompiled(package, compilation);
    }

    public static EffectScriptCompilation Load(EffectScriptPackage package, EffectScriptCompilationRequest request) =>
        LoadedScriptPackageHelpers.LoadAndCreate(package.Image, loadedPackage =>
            new EffectScriptCompilation(loadedPackage, loadedPackage.CreateHostInvoker<Func<SpaceEffectScriptContext, ValueTask>>(EffectScriptCompiler.DeclarationName), request, package.Script.ToFacts()));
}

public sealed record EffectScriptPackagedAndCompiled(EffectScriptPackage Package, EffectScriptCompilation Compilation);
