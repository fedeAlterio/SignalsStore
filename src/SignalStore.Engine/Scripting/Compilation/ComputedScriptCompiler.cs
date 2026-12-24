using SignalStore.Contracts.Validation;
using SignalStore.Engine.Scripting.Compilation.Schemas;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation;

public sealed class ComputedScriptCompiler : IDisposable
{
    readonly LeasedCache<ComputedScriptCompilationRequest, ComputedScriptCompilation> _compilationsByRequest;
    readonly ReusableComputedScriptSchemas _reusableSchemas = new(ScriptLimits.MaximumReusableSchemas);

    public ComputedScriptCompiler() : this(ScriptLimits.MaximumIdleCachedCompilations)
    {
    }

    public ComputedScriptCompiler(int maximumIdleCachedCompilations)
    {
        _compilationsByRequest = new LeasedCache<ComputedScriptCompilationRequest, ComputedScriptCompilation>(maximumIdleCachedCompilations);
    }

    public Lease<ComputedScriptCompilation> Compile(ComputedScriptCompilationRequest request) =>
        _compilationsByRequest.Acquire(request, () => CompileSharingASchemaOrWithItsOwnWhenSharingFails(request));

    public Lease<ComputedScriptCompilation>? TryLeaseTheCompiled(ComputedScriptCompilationRequest request) =>
        _compilationsByRequest.TryAcquireExisting(request);

    public Lease<ComputedScriptCompilation> AdoptTheCompiled(ComputedScriptCompilationRequest request, ComputedScriptCompilation compilation) =>
        _compilationsByRequest.AcquireOrAdopt(request, compilation);

    public void Dispose()
    {
        _compilationsByRequest.Dispose();
        _reusableSchemas.Dispose();
    }

    ComputedScriptCompilation CompileSharingASchemaOrWithItsOwnWhenSharingFails(ComputedScriptCompilationRequest request)
    {
        try
        {
            return ComputedScriptBatchCompilation.CompileTogether([request], _reusableSchemas)[0];
        }
        catch (SignalStoreValidationException)
        {
            return ComputedScriptBatchCompilation.CompileWithItsOwnSchema(request);
        }
    }
}
