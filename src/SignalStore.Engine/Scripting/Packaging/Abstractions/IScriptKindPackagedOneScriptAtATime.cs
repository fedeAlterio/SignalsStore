using SignalStore.Engine.Scripting.Packaging.Dtos;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Packaging.Abstractions;

public interface IScriptKindPackagedOneScriptAtATime<TRequest, TCompilation, TPackage>
    where TRequest : notnull
    where TCompilation : class, IDisposable
{
    ScriptPackageKind Kind { get; }

    IReadOnlyList<TPackage> PackagesOfThisKind(IReadOnlyList<SpaceScriptPackage> packages);

    SpaceScriptPackage ToSpaceScriptPackage(TPackage package);

    Guid IdOf(TPackage package);

    string FingerprintOf(TPackage package);

    string RequestKeyStoredIn(TPackage package);

    string RequestKeyOf(TRequest request);

    TCompilation Load(TPackage package, TRequest request);

    (TPackage Package, Lease<TCompilation> Compilation) PackageAndCompile(TRequest request);

    Lease<TCompilation> Compile(TRequest request);

    Lease<TCompilation>? TryLeaseTheCompiled(TRequest request);

    Lease<TCompilation> AdoptTheCompiled(TRequest request, TCompilation compilation);
}
