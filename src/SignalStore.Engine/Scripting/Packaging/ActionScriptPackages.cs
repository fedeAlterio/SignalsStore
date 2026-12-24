using Microsoft.Extensions.Logging;
using ScriptFoundry;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Scripting.Compilation.Actions;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Scripting.Packaging.Abstractions;
using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Scripting.Packaging.Helpers;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Packaging;

public sealed class ActionScriptPackages(ActionScriptCompiler compiler, ScriptPackageStoreToleratingFailures store, ILogger<ActionScriptPackages> logger)
    : IScriptKindPackagedOneScriptAtATime<ActionScriptCompilationRequest, ActionScriptCompilation, ActionScriptPackage>
{
    public ValueTask<ScriptPreparation<ActionScriptCompilation>[]> PrepareTheScriptsOfTheActivation(Guid spaceId, IReadOnlyList<ActionScriptCompilationRequest> requests, CancellationToken cancellationToken) =>
        Store.PrepareTheScriptsOfTheActivation(spaceId, requests, cancellationToken);

    public ValueTask<ScriptPreparation<ActionScriptCompilation>[]> PrepareTheScriptsOfAChange(Guid spaceId, IReadOnlyList<ActionScriptCompilationRequest> requests, CancellationToken cancellationToken) =>
        Store.PrepareTheScriptsOfAChange(spaceId, requests, cancellationToken);

    public bool CompilesWithoutError(ActionScriptCompilationRequest request) => Store.CompilesWithoutError(request);

    public ScriptPackageKind Kind => ScriptPackageKind.Action;

    public IReadOnlyList<ActionScriptPackage> PackagesOfThisKind(IReadOnlyList<SpaceScriptPackage> packages) => packages.ActionPackages();

    public SpaceScriptPackage ToSpaceScriptPackage(ActionScriptPackage package) => package;

    public Guid IdOf(ActionScriptPackage package) => package.Id;

    public string FingerprintOf(ActionScriptPackage package) => package.Fingerprint;

    public string RequestKeyStoredIn(ActionScriptPackage package) => package.Script.RequestKey;

    public string RequestKeyOf(ActionScriptCompilationRequest request) => request.RequestKey();

    public ActionScriptCompilation Load(ActionScriptPackage package, ActionScriptCompilationRequest request) =>
        LoadedScriptPackageHelpers.LoadAndCreate(package.Image, loadedPackage => new ActionScriptCompilation(
            loadedPackage,
            request.Action.Guard.Value is GuardedAction
                ? loadedPackage.CreateHostInvoker<Func<SpaceScriptContext, bool>>(ActionScriptCompiler.ConditionDeclarationName)
                : ActionScriptCompiler.AllowsEveryInvocation,
            loadedPackage.CreateHostInvoker<Func<SpaceActionScriptContext, ValueTask>>(ActionScriptCompiler.SourceDeclarationName),
            request));

    public (ActionScriptPackage Package, Lease<ActionScriptCompilation> Compilation) PackageAndCompile(ActionScriptCompilationRequest request)
    {
        var (compilation, image) = ActionScriptCompiler.CompileWithItsOwnSchemas(request, static (schemas, batch) => ScriptPackage.Export(schemas, batch));
        return (new ActionScriptPackage(Guid.NewGuid(), ScriptPackageFingerprintHelpers.FingerprintOfThisBuild, image, new PackagedActionScript(request.RequestKey())), AdoptTheCompiled(request, compilation));
    }

    public Lease<ActionScriptCompilation> Compile(ActionScriptCompilationRequest request) => compiler.Compile(request);

    public Lease<ActionScriptCompilation>? TryLeaseTheCompiled(ActionScriptCompilationRequest request) => compiler.TryLeaseTheCompiled(request);

    public Lease<ActionScriptCompilation> AdoptTheCompiled(ActionScriptCompilationRequest request, ActionScriptCompilation compilation) => compiler.AdoptTheCompiled(request, compilation);

    OneScriptPerPackageStore<ActionScriptCompilationRequest, ActionScriptCompilation, ActionScriptPackage> Store => new(this, store, logger);
}
