namespace SignalStore.Engine.Scripting.Compilation.Schemas;

public sealed class ReusableComputedScriptSchemas(int capacity) : IDisposable
{
    readonly Lock _gate = new();
    readonly LinkedList<SharedComputedScriptSchema> _schemasByRecentUse = new();

    public SharedComputedScriptSchema? TryRetainASchemaCovering(ComputedScriptCompilationRequest request)
    {
        lock (_gate)
        {
            for (var node = _schemasByRecentUse.Last; node is not null; node = node.Previous)
            {
                if (node.Value.Inputs.Covers(request))
                {
                    return RetainAsTheMostRecentlyUsed(node);
                }
            }

            return null;
        }
    }

    public void Add(SharedComputedScriptSchema schema)
    {
        SharedComputedScriptSchema? retired = null;
        lock (_gate)
        {
            schema.MarkCached();
            _schemasByRecentUse.AddLast(schema);
            if (_schemasByRecentUse.Count > capacity)
            {
                retired = _schemasByRecentUse.First!.Value;
                _schemasByRecentUse.RemoveFirst();
            }
        }

        retired?.RetireFromTheCache();
    }

    public void Dispose()
    {
        List<SharedComputedScriptSchema> retired;
        lock (_gate)
        {
            retired = [.. _schemasByRecentUse];
            _schemasByRecentUse.Clear();
        }

        foreach (var schema in retired)
        {
            schema.RetireFromTheCache();
        }
    }

    SharedComputedScriptSchema RetainAsTheMostRecentlyUsed(LinkedListNode<SharedComputedScriptSchema> node)
    {
        _schemasByRecentUse.Remove(node);
        _schemasByRecentUse.AddLast(node);
        node.Value.RetainForACompilation();
        return node.Value;
    }
}
