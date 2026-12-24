using SignalStore.Engine.Scripting.Packaging.Dtos;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public union PackageOfACatalog(CatalogWithoutAPackage, FunctionCatalogScriptPackage);

public sealed record CatalogWithoutAPackage
{
    public static CatalogWithoutAPackage Instance { get; } = new();
}
