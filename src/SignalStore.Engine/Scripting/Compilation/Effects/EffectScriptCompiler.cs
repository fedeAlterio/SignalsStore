using ScriptFoundry;
using SignalStore.Engine.Scripting.Compilation.Effects.Helpers;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation.Effects;

public sealed class EffectScriptCompiler : IDisposable
{
    public const string DeclarationName = "effect";

    readonly LeasedCache<EffectScriptCompilationRequest, EffectScriptCompilation> _compilationsByRequest;

    public EffectScriptCompiler() : this(ScriptLimits.MaximumIdleCachedCompilations)
    {
    }

    public EffectScriptCompiler(int maximumIdleCachedCompilations)
    {
        _compilationsByRequest = new LeasedCache<EffectScriptCompilationRequest, EffectScriptCompilation>(maximumIdleCachedCompilations);
    }

    public Lease<EffectScriptCompilation> Compile(EffectScriptCompilationRequest request) =>
        _compilationsByRequest.Acquire(request, () => CompileWithItsOwnSchema(request, static (_, _) => false).Compilation);

    public Lease<EffectScriptCompilation>? TryLeaseTheCompiled(EffectScriptCompilationRequest request) =>
        _compilationsByRequest.TryAcquireExisting(request);

    public Lease<EffectScriptCompilation> AdoptTheCompiled(EffectScriptCompilationRequest request, EffectScriptCompilation compilation) =>
        _compilationsByRequest.AcquireOrAdopt(request, compilation);

    public void Dispose() => _compilationsByRequest.Dispose();

    public static (EffectScriptCompilation Compilation, TTaken TakenBeforeDiscarding) CompileWithItsOwnSchema<TTaken>(EffectScriptCompilationRequest request, Func<ScriptContextSchema, CompiledScriptBatch, TTaken> takeBeforeTheCompilationDataIsDiscarded)
    {
        ScriptContextSchema? schema = null;
        CompiledScriptBatch? batch = null;
        try
        {
            schema = ScriptContextSchema.Create(request.ToSchemaConfiguration());
            batch = ScriptCompilerConfiguration.Create([schema]).CompileBatch([request.ToScriptDefinition(DeclarationName, schema)]);
            var run = schema.CreateHostInvoker<Func<SpaceEffectScriptContext, ValueTask>>(batch.Functions[DeclarationName]);
            var facts = batch.Analyses[DeclarationName].FactsOfAnEffect();
            var taken = takeBeforeTheCompilationDataIsDiscarded(schema, batch);
            batch.DiscardCompilationData();
            schema.DiscardCompilationData();
            return (new EffectScriptCompilation(new CompiledEffectWithItsSchema(batch, schema), run, request, facts), taken);
        }
        catch (Exception failure)
        {
            batch?.Dispose();
            schema?.Dispose();
            if (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
            {
                throw failure.ToScriptRejection();
            }

            throw;
        }
    }

    sealed class CompiledEffectWithItsSchema(CompiledScriptBatch batch, ScriptContextSchema schema) : IDisposable
    {
        public void Dispose()
        {
            batch.Dispose();
            schema.Dispose();
        }
    }
}
