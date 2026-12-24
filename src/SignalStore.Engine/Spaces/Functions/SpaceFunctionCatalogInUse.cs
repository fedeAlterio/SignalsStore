using SignalsDotnet;
using SignalStore.Engine.Scripting.SpaceFunctions;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Spaces.Functions;

public sealed class SpaceFunctionCatalogInUse : IDisposable
{
    readonly Signal<CompiledSpaceFunctionCatalog> _catalogThatCallersFollow = new(CompiledSpaceFunctionCatalog.Empty);
    Lease<CompiledSpaceFunctionCatalog>? _catalogLease;

    public CompiledSpaceFunctionCatalog Catalog => _catalogThatCallersFollow.UntrackedValue;

    public void FollowTheChangesOfTheCatalog() => _ = _catalogThatCallersFollow.Value;

    public Lease<CompiledSpaceFunctionCatalog>? RetainTheCatalog() => _catalogLease?.Retain();

    public void Replace(Lease<CompiledSpaceFunctionCatalog> catalog)
    {
        var previous = _catalogLease;
        _catalogLease = catalog;
        _catalogThatCallersFollow.Value = catalog.Value;
        previous?.Dispose();
    }

    public void Dispose()
    {
        _catalogLease?.Dispose();
        _catalogLease = null;
    }
}
