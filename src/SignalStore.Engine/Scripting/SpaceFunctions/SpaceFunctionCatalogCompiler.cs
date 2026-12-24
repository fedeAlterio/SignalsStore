using SignalStore.Engine.Contracts.Functions;
using SignalStore.Engine.Contracts.Functions.Helpers;
using SignalStore.Engine.Contracts.Tools;
using SignalStore.Engine.Scripting.Compilation;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.SpaceFunctions;

public sealed class SpaceFunctionCatalogCompiler : IDisposable
{
    readonly LeasedCache<ValueEqualList<SpaceFunctionDefinition>, CompiledSpaceFunctionCatalog> _catalogsByFunctions = new(ScriptLimits.MaximumIdleCachedCompilations);

    public Lease<CompiledSpaceFunctionCatalog> CompileOnce(ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder, Func<CompiledSpaceFunctionCatalog> compile) =>
        _catalogsByFunctions.Acquire(functionsInNameOrder, compile);

    public Lease<CompiledSpaceFunctionCatalog>? TryLeaseTheCompiled(ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder) =>
        _catalogsByFunctions.TryAcquireExisting(functionsInNameOrder);

    public Lease<CompiledSpaceFunctionCatalog> AdoptTheCompiled(ValueEqualList<SpaceFunctionDefinition> functionsInNameOrder, CompiledSpaceFunctionCatalog catalog) =>
        _catalogsByFunctions.AcquireOrAdopt(functionsInNameOrder, catalog);

    public static ValueEqualList<SpaceFunctionDefinition> FunctionsInNameOrder(IReadOnlyList<SpaceFunctionDefinition> functions) =>
        new(functions.OrderBy(static function => function.Name.Text, StringComparer.Ordinal));

    public static Lease<CompiledSpaceFunctionCatalog> LeaseOfTheEmptyCatalog() =>
        new(CompiledSpaceFunctionCatalog.Empty, static () => { }, LeaseOfTheEmptyCatalog);

    public void Dispose() => _catalogsByFunctions.Dispose();
}
