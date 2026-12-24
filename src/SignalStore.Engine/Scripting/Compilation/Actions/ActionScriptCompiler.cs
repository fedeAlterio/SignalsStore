using ScriptFoundry;
using SignalStore.Contracts.Validation;
using SignalStore.Engine.Contracts.Actions;
using SignalStore.Engine.Scripting.Compilation.Effects.Helpers;
using SignalStore.Engine.Scripting.Compilation.Helpers;
using SignalStore.Engine.Scripting.Context;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation.Actions;

public sealed class ActionScriptCompiler : IDisposable
{
    public const string SourceDeclarationName = "action";
    public const string ConditionDeclarationName = "condition";

    readonly LeasedCache<ActionScriptCompilationRequest, ActionScriptCompilation> _compilationsByRequest;

    public ActionScriptCompiler() : this(ScriptLimits.MaximumIdleCachedCompilations)
    {
    }

    public ActionScriptCompiler(int maximumIdleCachedCompilations)
    {
        _compilationsByRequest = new LeasedCache<ActionScriptCompilationRequest, ActionScriptCompilation>(maximumIdleCachedCompilations);
    }

    public Lease<ActionScriptCompilation> Compile(ActionScriptCompilationRequest request) =>
        _compilationsByRequest.Acquire(request, () => CompileWithItsOwnSchemas(request, static (_, _) => 0).Compilation);

    public Lease<ActionScriptCompilation>? TryLeaseTheCompiled(ActionScriptCompilationRequest request) =>
        _compilationsByRequest.TryAcquireExisting(request);

    public Lease<ActionScriptCompilation> AdoptTheCompiled(ActionScriptCompilationRequest request, ActionScriptCompilation compilation) =>
        _compilationsByRequest.AcquireOrAdopt(request, compilation);

    public void Dispose() => _compilationsByRequest.Dispose();

    public static (ActionScriptCompilation Compilation, TTaken TakenBeforeDiscarding) CompileWithItsOwnSchemas<TTaken>(ActionScriptCompilationRequest request, Func<IReadOnlyList<ScriptContextSchema>, CompiledScriptBatch, TTaken> takeBeforeTheCompilationDataIsDiscarded)
    {
        ScriptContextSchema? sourceSchema = null;
        ScriptContextSchema? conditionSchema = null;
        CompiledScriptBatch? batch = null;
        try
        {
            var schemas = ScriptContextSchema.CreateMany([request.ToSchemaConfigurationOfTheSource(), request.ToSchemaConfigurationOfTheCondition()]);
            sourceSchema = schemas[0];
            conditionSchema = schemas[1];
            batch = ScriptCompilerConfiguration.Create([sourceSchema, conditionSchema]).CompileBatch(ScriptDefinitionsOf(request, sourceSchema, conditionSchema));
            var run = sourceSchema.CreateHostInvoker<Func<SpaceActionScriptContext, ValueTask>>(batch.Functions[SourceDeclarationName]);
            var allowsTheInvocation = ConditionOf(request, batch, conditionSchema);
            var taken = takeBeforeTheCompilationDataIsDiscarded([sourceSchema, conditionSchema], batch);
            batch.DiscardCompilationData();
            sourceSchema.DiscardCompilationData();
            conditionSchema.DiscardCompilationData();
            return (new ActionScriptCompilation(new CompiledActionWithItsSchemas(batch, sourceSchema, conditionSchema), allowsTheInvocation, run, request), taken);
        }
        catch (Exception failure)
        {
            batch?.Dispose();
            sourceSchema?.Dispose();
            conditionSchema?.Dispose();
            if (failure.IsAFailureOfTheScriptRatherThanOfTheMachine())
            {
                throw failure.ToScriptRejection();
            }

            throw;
        }
    }

    static IReadOnlyList<ScriptDefinition> ScriptDefinitionsOf(ActionScriptCompilationRequest request, ScriptContextSchema sourceSchema, ScriptContextSchema conditionSchema)
    {
        var source = ScriptDefinition.Create(SourceDeclarationName, request.Action.Source, typeof(Func<,>).MakeGenericType(sourceSchema.ContextType, typeof(ValueTask)), "context")
            .WithFirstParameterMembersInScope();
        return request.Action.Guard.Value switch
        {
            GuardedAction guarded => [source, ScriptDefinition.Create(ConditionDeclarationName, guarded.Condition, typeof(Func<,>).MakeGenericType(conditionSchema.ContextType, typeof(bool)), "context").WithFirstParameterMembersInScope()],
            _ => [source]
        };
    }

    static Func<SpaceScriptContext, bool> ConditionOf(ActionScriptCompilationRequest request, CompiledScriptBatch batch, ScriptContextSchema conditionSchema) =>
        request.Action.Guard.Value is GuardedAction
            ? conditionSchema.CreateHostInvoker<Func<SpaceScriptContext, bool>>(batch.Functions[ConditionDeclarationName])
            : AllowsEveryInvocation;

    public static bool AllowsEveryInvocation(SpaceScriptContext context) => true;

    sealed class CompiledActionWithItsSchemas(CompiledScriptBatch batch, ScriptContextSchema sourceSchema, ScriptContextSchema conditionSchema) : IDisposable
    {
        public void Dispose()
        {
            batch.Dispose();
            sourceSchema.Dispose();
            conditionSchema.Dispose();
        }
    }
}
