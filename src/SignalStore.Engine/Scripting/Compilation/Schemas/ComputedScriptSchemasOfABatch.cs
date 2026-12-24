using ScriptFoundry;

namespace SignalStore.Engine.Scripting.Compilation.Schemas;

public sealed class ComputedScriptSchemasOfABatch
{
    readonly SharedComputedScriptSchema[] _schemaOfEveryScript;
    readonly List<SharedComputedScriptSchema> _referencesHeldByTheBatch;
    readonly List<SharedComputedScriptSchema> _newSchemas;

    ComputedScriptSchemasOfABatch(SharedComputedScriptSchema[] schemaOfEveryScript, List<SharedComputedScriptSchema> referencesHeldByTheBatch, List<SharedComputedScriptSchema> newSchemas)
    {
        _schemaOfEveryScript = schemaOfEveryScript;
        _referencesHeldByTheBatch = referencesHeldByTheBatch;
        _newSchemas = newSchemas;
    }

    public IReadOnlyList<SharedComputedScriptSchema> ReferencesHeldByTheBatch => _referencesHeldByTheBatch;

    public IReadOnlyList<ScriptContextSchema> DistinctSchemas => [.. _referencesHeldByTheBatch.Select(shared => shared.Schema).Distinct()];

    public static ComputedScriptSchemasOfABatch PlanFor(IReadOnlyList<ComputedScriptCompilationRequest> requests, ReusableComputedScriptSchemas reusableSchemas)
    {
        var schemaOfEveryScript = new SharedComputedScriptSchema[requests.Count];
        var cachedSchemasRetained = new List<SharedComputedScriptSchema>();
        var scriptsSharingNewSchemas = new List<ScriptsSharingOneNewSchema>();
        for (var index = 0; index < requests.Count; index++)
        {
            if (reusableSchemas.TryRetainASchemaCovering(requests[index]) is { } cached)
            {
                schemaOfEveryScript[index] = cached;
                cachedSchemasRetained.Add(cached);
            }
            else
            {
                GiveTheScriptToTheFirstNewSchemaThatTakesIt(scriptsSharingNewSchemas, requests[index], index);
            }
        }

        var newSchemas = CreateTheNewSchemasAbandoningTheCachedOnesOnFailure(scriptsSharingNewSchemas, cachedSchemasRetained, schemaOfEveryScript);
        return new ComputedScriptSchemasOfABatch(schemaOfEveryScript, [.. cachedSchemasRetained, .. newSchemas], newSchemas);
    }

    public SharedComputedScriptSchema SchemaOf(int scriptIndex) => _schemaOfEveryScript[scriptIndex];

    public void CompletedSuccessfully(ReusableComputedScriptSchemas reusableSchemas)
    {
        foreach (var schema in _newSchemas)
        {
            reusableSchemas.Add(schema);
        }

        FinishTheCompilationOf(_referencesHeldByTheBatch);
    }

    public void Abandoned() => FinishTheCompilationAndReleaseEveryReferenceOf(_referencesHeldByTheBatch);

    static void GiveTheScriptToTheFirstNewSchemaThatTakesIt(List<ScriptsSharingOneNewSchema> scriptsSharingNewSchemas, ComputedScriptCompilationRequest request, int scriptIndex)
    {
        if (!scriptsSharingNewSchemas.Any(scripts => scripts.TryTake(request, scriptIndex)))
        {
            scriptsSharingNewSchemas.Add(ScriptsSharingOneNewSchema.StartedBy(request, scriptIndex));
        }
    }

    static List<SharedComputedScriptSchema> CreateTheNewSchemasAbandoningTheCachedOnesOnFailure(
        List<ScriptsSharingOneNewSchema> scriptsSharingNewSchemas,
        List<SharedComputedScriptSchema> cachedSchemasRetained,
        SharedComputedScriptSchema[] schemaOfEveryScript)
    {
        try
        {
            return CreateTheNewSchemas(scriptsSharingNewSchemas, schemaOfEveryScript);
        }
        catch
        {
            FinishTheCompilationAndReleaseEveryReferenceOf(cachedSchemasRetained);
            throw;
        }
    }

    static List<SharedComputedScriptSchema> CreateTheNewSchemas(List<ScriptsSharingOneNewSchema> scriptsSharingNewSchemas, SharedComputedScriptSchema[] schemaOfEveryScript)
    {
        if (scriptsSharingNewSchemas.Count == 0)
        {
            return [];
        }

        var inputsOfEveryNewSchema = scriptsSharingNewSchemas.Select(scripts => scripts.Inputs.ToSchemaInputs()).ToArray();
        var schemas = ScriptContextSchema.CreateMany([.. inputsOfEveryNewSchema.Select(inputs => inputs.ToSchemaConfiguration())]);
        var newSchemas = new List<SharedComputedScriptSchema>(schemas.Count);
        for (var schemaIndex = 0; schemaIndex < schemas.Count; schemaIndex++)
        {
            var shared = new SharedComputedScriptSchema(schemas[schemaIndex], inputsOfEveryNewSchema[schemaIndex]);
            newSchemas.Add(shared);
            foreach (var scriptIndex in scriptsSharingNewSchemas[schemaIndex].ScriptIndexes)
            {
                schemaOfEveryScript[scriptIndex] = shared;
            }
        }

        return newSchemas;
    }

    static void FinishTheCompilationOf(IEnumerable<SharedComputedScriptSchema> schemas)
    {
        foreach (var schema in schemas)
        {
            schema.FinishTheCompilation();
        }
    }

    static void FinishTheCompilationAndReleaseEveryReferenceOf(IEnumerable<SharedComputedScriptSchema> schemas)
    {
        foreach (var schema in schemas)
        {
            schema.FinishTheCompilation();
            schema.Release();
        }
    }
}
