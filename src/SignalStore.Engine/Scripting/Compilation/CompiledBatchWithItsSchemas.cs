using ScriptFoundry;
using SignalStore.Engine.Scripting.Compilation.Schemas;

namespace SignalStore.Engine.Scripting.Compilation;

public sealed class CompiledBatchWithItsSchemas(CompiledScriptBatch batch, IReadOnlyList<SharedComputedScriptSchema> schemaReferences) : IDisposable
{
    public void Dispose()
    {
        batch.Dispose();
        foreach (var schema in schemaReferences)
        {
            schema.Release();
        }
    }
}
