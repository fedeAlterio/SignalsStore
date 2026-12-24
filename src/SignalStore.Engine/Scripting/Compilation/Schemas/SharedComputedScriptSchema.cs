using ScriptFoundry;
using SignalStore.Engine.Tools;

namespace SignalStore.Engine.Scripting.Compilation.Schemas;

public sealed class SharedComputedScriptSchema
{
    readonly Lock _gate = new();
    readonly ReferenceCountedDisposable _references;
    SchemaCompilationDataPhase _compilationDataPhase = new CompilationDataKeptWhileCompiling(1);

    public SharedComputedScriptSchema(ScriptContextSchema schema, ComputedScriptSchemaInputs inputs)
    {
        Schema = schema;
        Inputs = inputs;
        _references = new ReferenceCountedDisposable(schema, 1);
    }

    public ScriptContextSchema Schema { get; }

    public ComputedScriptSchemaInputs Inputs { get; }

    public void RetainForACompilation()
    {
        lock (_gate)
        {
            _compilationDataPhase = _compilationDataPhase.Value switch
            {
                CompilationDataKeptWhileCompiling compiling => new CompilationDataKeptWhileCompiling(compiling.CompilationsInProgress + 1),
                CompilationDataKeptInTheCache cached => new CompilationDataKeptInTheCache(cached.CompilationsInProgress + 1),
                _ => throw new InvalidOperationException("A schema whose compilation data is discarded cannot compile again.")
            };
        }

        _references.Retain();
    }

    public void MarkCached()
    {
        lock (_gate)
        {
            _compilationDataPhase = _compilationDataPhase.Value switch
            {
                CompilationDataKeptWhileCompiling compiling => new CompilationDataKeptInTheCache(compiling.CompilationsInProgress),
                _ => throw new InvalidOperationException("Only a schema still compiling can enter the cache.")
            };
        }

        _references.Retain();
    }

    public void FinishTheCompilation()
    {
        lock (_gate)
        {
            _compilationDataPhase = _compilationDataPhase.Value switch
            {
                CompilationDataKeptWhileCompiling { CompilationsInProgress: 1 } => DiscardTheCompilationData(),
                CompilationDataKeptWhileCompiling compiling => new CompilationDataKeptWhileCompiling(compiling.CompilationsInProgress - 1),
                CompilationDataKeptInTheCache cached => new CompilationDataKeptInTheCache(cached.CompilationsInProgress - 1),
                _ => _compilationDataPhase
            };
        }
    }

    public void RetireFromTheCache()
    {
        lock (_gate)
        {
            _compilationDataPhase = _compilationDataPhase.Value switch
            {
                CompilationDataKeptInTheCache { CompilationsInProgress: 0 } => DiscardTheCompilationData(),
                CompilationDataKeptInTheCache cached => new CompilationDataKeptWhileCompiling(cached.CompilationsInProgress),
                _ => _compilationDataPhase
            };
        }

        Release();
    }

    public void Release() => _references.Release();

    CompilationDataDiscarded DiscardTheCompilationData()
    {
        Schema.DiscardCompilationData();
        return CompilationDataDiscarded.Instance;
    }

    union SchemaCompilationDataPhase(CompilationDataKeptWhileCompiling, CompilationDataKeptInTheCache, CompilationDataDiscarded);

    sealed record CompilationDataKeptWhileCompiling(int CompilationsInProgress);

    sealed record CompilationDataKeptInTheCache(int CompilationsInProgress);

    sealed record CompilationDataDiscarded
    {
        public static CompilationDataDiscarded Instance { get; } = new();
    }
}
