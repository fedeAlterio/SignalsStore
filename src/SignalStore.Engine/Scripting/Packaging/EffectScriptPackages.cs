using Microsoft.Extensions.Logging;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Effects;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class EffectScriptPackages(EffectScriptCompiler compiler, ScriptPackageStoreToleratingFailures store, ILogger<EffectScriptPackages> logger)
    : IScriptKindPackagedOneScriptAtATime<EffectScriptCompilationRequest, EffectScriptCompilation, EffectScriptPackage>
{
    public ValueTask<ScriptPreparation<EffectScriptCompilation>[]> PrepareTheScriptsOfTheActivation(Guid spaceId, IReadOnlyList<EffectScriptCompilationRequest> requests, CancellationToken cancellationToken) =>
        Store.PrepareTheScriptsOfTheActivation(spaceId, requests, cancellationToken);

    public ValueTask<ScriptPreparation<EffectScriptCompilation>[]> PrepareTheScriptsOfAChange(Guid spaceId, IReadOnlyList<EffectScriptCompilationRequest> requests, CancellationToken cancellationToken) =>
        Store.PrepareTheScriptsOfAChange(spaceId, requests, cancellationToken);

    public bool CompilesWithoutError(EffectScriptCompilationRequest request) => Store.CompilesWithoutError(request);

    public ScriptPackageKind Kind => ScriptPackageKind.Effect;

    public IReadOnlyList<EffectScriptPackage> PackagesOfThisKind(IReadOnlyList<SpaceScriptPackage> packages) => packages.EffectPackages();

    public SpaceScriptPackage ToSpaceScriptPackage(EffectScriptPackage package) => package;

    public Guid IdOf(EffectScriptPackage package) => package.Id;

    public string FingerprintOf(EffectScriptPackage package) => package.Fingerprint;

    public string RequestKeyStoredIn(EffectScriptPackage package) => package.Script.RequestKey;

    public string RequestKeyOf(EffectScriptCompilationRequest request) => request.RequestKey();

    public EffectScriptCompilation Load(EffectScriptPackage package, EffectScriptCompilationRequest request) => EffectScriptPackaging.Load(package, request);

    public (EffectScriptPackage Package, Lease<EffectScriptCompilation> Compilation) PackageAndCompile(EffectScriptCompilationRequest request)
    {
        var packagedAndCompiled = EffectScriptPackaging.PackageAndCompile(request);
        return (packagedAndCompiled.Package, AdoptTheCompiled(request, packagedAndCompiled.Compilation));
    }

    public Lease<EffectScriptCompilation> Compile(EffectScriptCompilationRequest request) => compiler.Compile(request);

    public Lease<EffectScriptCompilation>? TryLeaseTheCompiled(EffectScriptCompilationRequest request) => compiler.TryLeaseTheCompiled(request);

    public Lease<EffectScriptCompilation> AdoptTheCompiled(EffectScriptCompilationRequest request, EffectScriptCompilation compilation) => compiler.AdoptTheCompiled(request, compilation);

    OneScriptPerPackageStore<EffectScriptCompilationRequest, EffectScriptCompilation, EffectScriptPackage> Store => new(this, store, logger);
}
